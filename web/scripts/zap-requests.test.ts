// @vitest-environment node
// Pins the request list of the signed-in CI ZAP scan (SEC-05, 14 D-04, D-36). getOperations() keeps only GET operations under
// /api/v1 from the committed OpenAPI snapshot and fills each path parameter with a fixed fake value, so the scanner can
// never send a POST, PUT, PATCH or DELETE, never reach /api/testing and never leave /api/v1. toRequestorJob() turns them into
// one passive GET request each. The generated plan has no active scan job.
import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import {
  AUTH_CHECK_PATH,
  getOperations,
  renderPlan,
  REQUESTOR_MARKER,
  runCli,
  SCANNER_USER_AGENT,
  toRequestorJob,
} from './zap-requests.mjs';

const ORIGIN = 'https://localhost:7028';
const SNAPSHOT_URL = new URL('../../tools/openapi-gen/openapi.v1.json', import.meta.url);
const TEMPLATE_URL = new URL('../../.github/zap/ci-signed-in-plan.yaml', import.meta.url);
const UUID = '00000000-0000-4000-8000-000000000000';

const SAMPLE = {
  paths: {
    '/api/v1/orders': {
      get: { parameters: [{ name: 'q', in: 'query', schema: { type: 'string' } }] },
      post: {},
    },
    '/api/v1/orders/{id}': {
      get: { parameters: [{ name: 'id', in: 'path', required: true, schema: { type: 'string', format: 'uuid' } }] },
      put: {},
      patch: {},
      delete: {},
    },
    '/api/v1/things/{count}': {
      get: {
        parameters: [
          { name: 'count', in: 'path', required: true, schema: { type: ['integer', 'string'], format: 'int32' } },
        ],
      },
    },
    '/api/v1/names/{name}': {
      parameters: [{ name: 'name', in: 'path', required: true, schema: { type: 'string' } }],
      get: {},
    },
    '/api/v1/auth/sign-in': { post: {} },
    '/api/v1/profile': { get: {} },
    '/api/v1/staff-money/{userId}/ledger': {
      get: { parameters: [{ name: 'userId', in: 'path', required: true, schema: { type: 'string', format: 'uuid' } }] },
    },
    '/api/testing/emails': { get: {} },
    '/api/testingish': { get: {} },
    '/api/v2/orders': { get: {} },
    '/health': { get: {} },
    '/api/v1': { get: {} },
  },
};

function realSnapshot(): unknown {
  return JSON.parse(readFileSync(SNAPSHOT_URL, 'utf8'));
}

describe('getOperations', () => {
  it('keeps only GET operations under /api/v1, sorted by path', () => {
    expect(getOperations(SAMPLE).map((operation) => operation.path)).toEqual([
      '/api/v1/names/{name}',
      '/api/v1/orders',
      '/api/v1/orders/{id}',
      '/api/v1/profile',
      '/api/v1/staff-money/{userId}/ledger',
      '/api/v1/things/{count}',
    ]);
  });

  it('never returns an operation for a path with only POST, PUT, PATCH or DELETE', () => {
    const paths = getOperations(SAMPLE).map((operation) => operation.path);
    expect(paths).not.toContain('/api/v1/auth/sign-in');
    for (const operation of getOperations(SAMPLE)) {
      expect(operation.method).toBe('GET');
    }
  });

  it('never returns /api/testing, another version or a path outside /api/v1', () => {
    const paths = getOperations(SAMPLE).map((operation) => operation.path);
    for (const path of paths) {
      expect(path.startsWith('/api/v1/')).toBe(true);
    }
    expect(paths).not.toContain('/api/testing/emails');
    expect(paths).not.toContain('/api/testingish');
    expect(paths).not.toContain('/api/v2/orders');
    expect(paths).not.toContain('/health');
    expect(paths).not.toContain('/api/v1');
  });

  it('fills every path parameter by its schema and leaves no brace', () => {
    const urls = Object.fromEntries(getOperations(SAMPLE).map((operation) => [operation.path, operation.requestPath]));
    expect(urls['/api/v1/orders/{id}']).toBe(`/api/v1/orders/${UUID}`);
    expect(urls['/api/v1/things/{count}']).toBe('/api/v1/things/1');
    expect(urls['/api/v1/names/{name}']).toBe('/api/v1/names/test');
    expect(urls['/api/v1/staff-money/{userId}/ledger']).toBe(`/api/v1/staff-money/${UUID}/ledger`);
    expect(urls['/api/v1/orders']).toBe('/api/v1/orders');
    for (const operation of getOperations(SAMPLE)) {
      expect(operation.requestPath).not.toMatch(/[{}]/);
    }
  });

  it('sends no query string, so no optional parameter is ever guessed', () => {
    for (const operation of getOperations(SAMPLE)) {
      expect(operation.requestPath).not.toContain('?');
    }
  });

  it('treats a missing or empty snapshot as no operations, never a crash', () => {
    expect(getOperations({})).toEqual([]);
    expect(getOperations({ paths: {} })).toEqual([]);
    expect(getOperations(null)).toEqual([]);
  });

  it('reads the committed snapshot: GET only, under /api/v1, no braces left', () => {
    const operations = getOperations(realSnapshot());
    expect(operations.length).toBeGreaterThanOrEqual(40);
    for (const operation of operations) {
      expect(operation.method).toBe('GET');
      expect(operation.requestPath.startsWith('/api/v1/')).toBe(true);
      expect(operation.requestPath).not.toContain('/api/testing');
      expect(operation.requestPath).not.toMatch(/[{}?]/);
    }
    expect(operations.map((operation) => operation.requestPath)).toContain(AUTH_CHECK_PATH);
  });
});

describe('toRequestorJob', () => {
  const operations = getOperations(SAMPLE);

  it('writes one GET request per operation and no active scan text', () => {
    const job = toRequestorJob(operations, ORIGIN);
    expect(job).toContain('- type: requestor');
    expect(job.match(/^\s+- url: /gm)).toHaveLength(operations.length);
    expect(job.match(/^\s+method: GET$/gm)).toHaveLength(operations.length);
    expect(job).not.toMatch(/activeScan/i);
    expect(job).not.toMatch(/method: (POST|PUT|PATCH|DELETE)/);
  });

  it('puts every request on the one origin with the scanner user agent', () => {
    const job = toRequestorJob(operations, ORIGIN);
    const urls = [...job.matchAll(/- url: (\S+)/g)].map((match) => match[1] ?? '');
    expect(urls).toHaveLength(operations.length);
    for (const url of urls) {
      expect(url.startsWith(`${ORIGIN}/api/v1/`)).toBe(true);
    }
    expect(job.match(/"User-Agent: [^"]+"/g)).toEqual(operations.map(() => `"User-Agent: ${SCANNER_USER_AGENT}"`));
  });

  it('puts no sign-in header and no variable in any request: ZAP adds the token from its own environment (14 D-161)', () => {
    const job = toRequestorJob(operations, ORIGIN);
    expect(job).not.toContain('Authorization');
    expect(job).not.toContain('${');
    expect(job).not.toMatch(/eyJ[A-Za-z0-9_-]/);
    expect(job.match(/^ +- "[^"]+"$/gm)).toEqual(
      operations.map(() => `          - "User-Agent: ${SCANNER_USER_AGENT}"`),
    );
  });

  it('names the signed-in check, and only that one, with an expected 200', () => {
    const job = toRequestorJob(getOperations(realSnapshot()), ORIGIN);
    expect(job.match(/responseCode: /g)).toEqual(['responseCode: ']);
    expect(job).toContain(`url: ${ORIGIN}${AUTH_CHECK_PATH}`);
    const block = job.slice(job.indexOf(`url: ${ORIGIN}${AUTH_CHECK_PATH}`));
    expect(block.split('- url:')[0]).toContain('responseCode: 200');
  });

  it('refuses an origin that is not https://localhost:<port>', () => {
    for (const origin of [
      'http://localhost:7028',
      'https://example.test',
      'https://localhost',
      'https://localhost:7028/',
      'https://127.0.0.1:7028',
    ]) {
      expect(() => toRequestorJob(operations, origin)).toThrow(/localhost/);
    }
  });

  it('refuses an operation that is not a plain GET under /api/v1', () => {
    expect(() =>
      toRequestorJob([{ path: '/api/v1/x', requestPath: '/api/v1/x', method: 'POST' }] as never, ORIGIN),
    ).toThrow(/GET/);
    expect(() =>
      toRequestorJob([{ path: '/api/testing/x', requestPath: '/api/testing/x', method: 'GET' }], ORIGIN),
    ).toThrow(/api\/v1/);
    expect(() => toRequestorJob([{ path: '/api/v1/x', requestPath: '/api/v1/x?a=1', method: 'GET' }], ORIGIN)).toThrow(
      /api\/v1/,
    );
  });
});

describe('renderPlan', () => {
  const template = readFileSync(TEMPLATE_URL, 'utf8');

  it('the template has the one marker and no request of its own', () => {
    expect(template.split(REQUESTOR_MARKER)).toHaveLength(2);
    expect(template).not.toContain('- url:');
  });

  it('puts the job where the marker was and keeps the plan passive and local', () => {
    const plan = renderPlan(template, getOperations(realSnapshot()), ORIGIN);
    expect(plan).not.toContain(REQUESTOR_MARKER);
    expect(plan.match(/- type: requestor/g)).toHaveLength(1);
    expect(plan).not.toMatch(/activeScan/i);
    expect(plan).not.toContain('- type: spider');
    expect(plan).toContain('- type: passiveScan-config');
    expect(plan).toContain('- type: passiveScan-wait');
    expect(plan).toContain(SCANNER_USER_AGENT);
  });

  it('the finished plan names no variable, so it can never carry a token reference (14 D-161)', () => {
    const plan = renderPlan(template, getOperations(realSnapshot()), ORIGIN);
    expect(plan).not.toContain('${');
    expect(plan).not.toMatch(/eyJ[A-Za-z0-9_-]/);
    expect(plan.match(/responseCode: 200/g)).toHaveLength(1);
    expect(plan.slice(plan.indexOf('responseCode: 200') - 400, plan.indexOf('responseCode: 200'))).toContain(
      `${ORIGIN}${AUTH_CHECK_PATH}`,
    );
  });

  it('refuses a template with no marker, so a plan is never written without its list', () => {
    expect(() => renderPlan('jobs: []', getOperations(SAMPLE), ORIGIN)).toThrow(/marker/);
  });
});

describe('runCli', () => {
  function run(args: readonly string[]) {
    const printed: string[] = [];
    const written = new Map<string, string>();
    const files = new Map<string, string>([
      ['snapshot', JSON.stringify(SAMPLE)],
      ['template', `jobs:\n${REQUESTOR_MARKER}\n`],
    ]);
    const status = runCli(
      args,
      {
        snapshotPath: 'snapshot',
        templatePath: 'template',
        outputPath: 'out/plan.yaml',
        readText: (file) => files.get(file) ?? '',
        writeText: (file, text) => written.set(file, text),
        print: (text) => printed.push(text),
      },
      ORIGIN,
    );
    return { status, printed, written };
  }

  it('--print-count prints only the number of GET operations and writes nothing', () => {
    const { status, printed, written } = run(['--print-count']);
    expect(status).toBe(0);
    expect(printed).toEqual(['6']);
    expect(written.size).toBe(0);
  });

  it('without a flag writes the finished plan to the output path', () => {
    const { status, printed, written } = run([]);
    expect(status).toBe(0);
    expect([...written.keys()]).toEqual(['out/plan.yaml']);
    expect(written.get('out/plan.yaml')).toContain('- type: requestor');
    expect(printed.join('\n')).toContain('6 GET requests');
  });

  it('an unknown argument is a usage error and writes nothing', () => {
    const { status, printed, written } = run(['--active']);
    expect(status).toBe(1);
    expect(written.size).toBe(0);
    expect(printed.join('\n')).toContain('Usage');
  });

  it('a snapshot with no GET operation fails, so an empty list is never scanned', () => {
    const printed: string[] = [];
    const status = runCli(
      [],
      {
        snapshotPath: 's',
        templatePath: 't',
        outputPath: 'o',
        readText: (file) => (file === 's' ? '{"paths":{}}' : `jobs:\n${REQUESTOR_MARKER}\n`),
        writeText: () => undefined,
        print: (text) => printed.push(text),
      },
      ORIGIN,
    );
    expect(status).toBe(1);
    expect(printed.join('\n')).toContain('no GET');
  });

  it('a list without the signed-in check path fails, so a scan that is not signed in is never counted as clean', () => {
    const printed: string[] = [];
    const without = { paths: { '/api/v1/orders': { get: {} } } };
    const status = runCli(
      [],
      {
        snapshotPath: 's',
        templatePath: 't',
        outputPath: 'o',
        readText: (file) => (file === 's' ? JSON.stringify(without) : `jobs:\n${REQUESTOR_MARKER}\n`),
        writeText: () => undefined,
        print: (text) => printed.push(text),
      },
      ORIGIN,
    );
    expect(status).toBe(1);
    expect(printed.join('\n')).toContain(AUTH_CHECK_PATH);
  });
});
