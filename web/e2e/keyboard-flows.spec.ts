// Claude's keyboard-only pass of the eight critical flows (A11Y-05, 14 D-08; plan 14-26). Each test walks one flow of
// docs/operations/a11y-manual-passes.md, one test.step per script step ("Flow N step N.M"), with page.keyboard only: Tab,
// Shift+Tab, Enter, Space, the arrows and Escape. Nothing is clicked or tapped. Opening an address stands for typing it in
// the address bar, and a file picker is answered through Playwright's file chooser. At each step the focused element's
// role and accessible name are checked, and each flow ends with a page-level axe check; the shared guard fails a test on
// any console error. Flows 6 and 7 run at 390 px with the keyboard (the touch gestures are the owner's VoiceOver pass).
// Runs on Chromium and Firefox (the plan's keyboard browsers); WebKit's Tab skips links unless a setting is on.
import { randomUUID } from 'node:crypto';
import type { APIRequestContext, Locator, Page, Request } from '@playwright/test';
import { codeFromEmail } from './auth.ts';
import { expect, expectNoAxeViolations, test, type Guard } from './fixtures.ts';
import { freshMobile, manilaDate, uniqueWord } from './helpers.ts';
import { withPhotoHost } from './photo-host-lock.ts';
import { apiToken, deleteOrderQuietly, drawJpeg } from './photos.ts';
import { withSiteContentLock } from './site-content-lock.ts';
import {
  BASKETBALL_JERSEY_ID,
  createOrder,
  createQuoteRequest,
  createStaff,
  latestEmail,
  readEmails,
  seedDemoSiteContent,
  type TestStaff,
} from './testing-api.ts';

const PHONE = { width: 390, height: 844 } as const;
const CODE_SUBJECT = 'is your CSPS sign-in code';
// A fake test-only password for flow 2; it passes the app's rules and is never a real one.
const NEW_PASSWORD = 'Kalesa#Burda2031';

test.describe.configure({ timeout: 480_000 });

test.beforeEach(() => {
  test.skip(
    !['chromium', 'firefox'].includes(test.info().project.name),
    'The keyboard pass runs on desktop Chromium and Firefox (14 D-08).',
  );
});

/** The element that has focus now. */
function focused(page: Page): Locator {
  return page.locator('*:focus');
}

/** The focused element has this role and accessible name. */
async function expectFocus(page: Page, role: Parameters<Page['getByRole']>[0], name: string | RegExp): Promise<void> {
  const element = focused(page);
  await expect(element).toHaveCount(1);
  await expect(element).toHaveRole(role);
  await expect(element).toHaveAccessibleName(name);
}

/** Whether `target` (one element) has focus. */
async function hasFocus(target: Locator): Promise<boolean> {
  return (await target.and(target.page().locator('*:focus')).count()) === 1;
}

/** Notes a clean-up that failed as a `cleanup` annotation, so it cannot replace the failure the test reports. */
function noteCleanupFailure(what: string, error: unknown): void {
  const reason = error instanceof Error ? error.message : String(error);
  test.info().annotations.push({ type: 'cleanup', description: `${what} was not removed: ${reason}` });
}

/** Removes a TEST order for good in a `finally`, whatever step it reached; one already gone is fine. */
async function removeOrderQuietly(page: Page, id: string, number: string): Promise<void> {
  try {
    const removed = await page.request.delete(`/api/v1/orders/${id}/permanent`, {
      headers: { 'X-CSPS-CSRF': '1', Authorization: `Bearer ${await apiToken(page)}` },
      params: { confirm: number },
    });
    expect([204, 404], `DELETE /api/v1/orders/${id}/permanent`).toContain(removed.status());
  } catch (error) {
    noteCleanupFailure(`Order ${number}`, error);
  }
}

/** Removes the TEST expense with this description for good in a `finally`, whether it is listed, deleted or gone. */
async function deleteExpenseQuietly(page: Page, description: string): Promise<void> {
  try {
    const headers = { 'X-CSPS-CSRF': '1', Authorization: `Bearer ${await apiToken(page)}` };
    for (const list of ['/api/v1/company-expenses', '/api/v1/company-expenses/deleted']) {
      const found = await page.request.get(list, { headers, params: { q: description } });
      expect(found.status(), `GET ${list}`).toBe(200);
      const { items } = (await found.json()) as { items: { id: string; description: string }[] };
      for (const item of items.filter((row) => row.description === description)) {
        const removed = await page.request.delete(`/api/v1/company-expenses/${item.id}/permanent`, { headers });
        expect([204, 404], `DELETE /api/v1/company-expenses/${item.id}/permanent`).toContain(removed.status());
      }
    }
  } catch (error) {
    noteCleanupFailure(`Expense ${description}`, error);
  }
}

/** How long step 1.12 watches for a resend request or email that must not come. */
const RESEND_WATCH_MS = 5_000;

/** Reads `count` every half second for `ms` and fails as soon as it is not 0. */
async function expectNoneFor(page: Page, ms: number, count: () => Promise<number>): Promise<void> {
  const until = Date.now() + ms;
  do {
    expect(await count(), 'nothing may be sent').toBe(0);
    await page.waitForTimeout(500);
  } while (Date.now() < until);
  expect(await count(), 'nothing may be sent').toBe(0);
}

/** A stable id for the focused element (empty when nothing is), kept in a WeakMap so the page is not changed. */
const FOCUS_ID = `(() => {
  const e = document.activeElement;
  if (!e || e === document.body) return '';
  const w = window;
  w.__kfFocus = w.__kfFocus || { ids: new WeakMap(), next: 1 };
  if (!w.__kfFocus.ids.has(e)) w.__kfFocus.ids.set(e, w.__kfFocus.next++);
  return String(w.__kfFocus.ids.get(e));
})()`;

/** Presses Tab (or Shift+Tab) until `target` has focus, at most `max` times each way. */
async function tabTo(page: Page, target: Locator, options: { max?: number; back?: boolean } = {}): Promise<void> {
  const max = options.max ?? 60;
  let back = options.back === true;
  let turned = false;
  let still = 0;
  for (let press = 0; press < (turned ? max * 2 : max); press += 1) {
    if (await hasFocus(target)) {
      return;
    }
    const before = await page.evaluate<string>(FOCUS_ID);
    await page.keyboard.press(back ? 'Shift+Tab' : 'Tab');
    still = before !== '' && (await page.evaluate<string>(FOCUS_ID)) === before ? still + 1 : 0;
    // Firefox stops at the first or last stop instead of wrapping like Chromium, so turn around once.
    // A date box also keeps focus while Tab moves through its parts, so wait for more presses than it has parts.
    if (!turned && still >= 8) {
      turned = true;
      back = !back;
    }
  }
  await expect(target).toBeFocused();
}

/** Presses Tab once and checks the next stop. */
async function nextStop(page: Page, role: Parameters<Page['getByRole']>[0], name: string | RegExp): Promise<void> {
  await page.keyboard.press('Tab');
  await expectFocus(page, role, name);
}

/** Selects the field's whole value and types over it. */
async function typeOver(page: Page, text: string): Promise<void> {
  await page.keyboard.press('ControlOrMeta+A');
  await page.keyboard.type(text);
}

/** Types an ISO date (yyyy-mm-dd) into a focused native date field, part by part in the en-US order. */
async function typeDate(page: Page, iso: string): Promise<void> {
  const [year, month, day] = iso.split('-');
  await page.keyboard.type(`${month ?? ''}${day ?? ''}${year ?? ''}`);
}

/** The focused element is inside `container`. */
async function expectFocusInside(container: Locator): Promise<void> {
  const now = container.page().locator('*:focus');
  await expect(container.locator('*:focus').or(container.and(now))).toHaveCount(1);
}

/** The field is marked required (the attribute or aria-required). */
async function expectRequired(target: Locator): Promise<void> {
  await expect(target.and(target.page().locator('[required], [aria-required="true"]'))).toHaveCount(1);
}

/** Notes what the walk saw where it differs from the script's words, for the record's Outcome column. */
function note(step: string, text: string): void {
  test.info().annotations.push({ type: `keyboard-note ${step}`, description: text });
}

/**
 * The first Tab after an in-app page change: the skip link (step 1.14) or the first field of the new page (step 2.1).
 * A browser continues from where the pressed control was, so the field is a logical stop too (WCAG 2.4.3). Which one is noted.
 */
async function firstTabAfterPageChange(page: Page, step: string, field: Locator): Promise<void> {
  await page.keyboard.press('Tab');
  const skip = page.getByRole('link', { name: 'Skip to main content' });
  await expect(skip.or(field).and(page.locator('*:focus'))).toHaveCount(1);
  const where = focused(page);
  const label =
    (await where.getAttribute('aria-label')) ?? (await where.getAttribute('name')) ?? (await where.textContent()) ?? '';
  note(step, `first Tab: ${(await hasFocus(skip)) ? 'skip link' : `"${label.trim()}"`}`);
}

/** Signs in through S1 and S2 by keyboard alone and waits for the admin shell. */
async function signInByKeyboard(page: Page, request: APIRequestContext, staff: TestStaff): Promise<void> {
  await page.goto('/admin/login');
  const email = page.getByRole('textbox', { name: 'Email' });
  await tabTo(page, email);
  await page.keyboard.type(staff.email);
  await page.keyboard.press('Tab');
  await page.keyboard.type(staff.password);
  await page.keyboard.press('Enter');
  await expect(page.getByRole('heading', { level: 1, name: 'Check your email' })).toBeVisible();
  const mail = await latestEmail(request, staff.email, { subject: CODE_SUBJECT });
  await expect(page.getByLabel('Digit 1 of 6')).toBeFocused();
  await page.keyboard.type(codeFromEmail(mail));
  await tabTo(page, page.getByRole('button', { name: 'Verify Code' }));
  await page.keyboard.press('Enter');
  await expect(page.getByRole('searchbox', { name: 'Search', exact: true })).toBeVisible();
}

/** A Manager made for one test and signed in by keyboard. */
async function signedInManager(page: Page, request: APIRequestContext, guard: Guard): Promise<TestStaff> {
  guard.expectStatus('/api/v1/auth/refresh', 401);
  const staff = await createStaff(request, 'Manager');
  await signInByKeyboard(page, request, staff);
  return staff;
}

test('@keyboard-flows Flow 1: sign in with the emailed code', async ({ page, request, guard }) => {
  guard.expectStatus('/api/v1/auth/refresh', 401);
  guard.expectStatus('/api/v1/auth/sign-in', 401);
  guard.expectStatus('/api/v1/auth/two-factor/verify', 400);
  const staff = await createStaff(request, 'Manager');
  const email = page.getByRole('textbox', { name: 'Email' });
  const password = page.getByLabel('Password', { exact: true });

  await test.step('Flow 1 step 1.1', async () => {
    await page.goto('/admin/login');
    await expect(page).toHaveTitle('Sign in · CSPS Admin');
    await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
    await page.keyboard.press('Tab');
    await expectFocus(page, 'link', 'Skip to main content');
  });

  await test.step('Flow 1 step 1.2', async () => {
    await page.keyboard.press('Enter');
    await expectFocusInside(page.getByRole('main'));
    await page.keyboard.press('Tab');
    await expect(email).toBeFocused();
  });

  await test.step('Flow 1 step 1.3', async () => {
    await expect(page.getByRole('heading', { level: 1, name: 'Sign in' })).toBeVisible();
    await expect(page.getByText('Use the email and password your manager set up for you.')).toBeVisible();
  });

  await test.step('Flow 1 step 1.4', async () => {
    await expectFocus(page, 'textbox', 'Email');
    await expectRequired(email);
    await expect(page.getByRole('form', { name: 'Sign in' })).toBeVisible();
  });

  await test.step('Flow 1 step 1.5', async () => {
    await page.keyboard.press('Tab');
    await expect(password).toBeFocused();
    await expectRequired(password);
    await nextStop(page, 'button', 'Show password');
    await expect(focused(page)).toHaveAttribute('aria-pressed', 'false');
    await page.keyboard.press('Space');
    await expectFocus(page, 'button', 'Hide password');
    await expect(focused(page)).toHaveAttribute('aria-pressed', 'true');
    await page.keyboard.press('Space');
    await expectFocus(page, 'button', 'Show password');
    await expect(focused(page)).toHaveAttribute('aria-pressed', 'false');
  });

  await test.step('Flow 1 step 1.6', async () => {
    await nextStop(page, 'checkbox', 'Keep me signed in');
    await expect(focused(page)).not.toBeChecked();
    await nextStop(page, 'link', 'Forgot password?');
    await nextStop(page, 'button', 'Sign In');
    await nextStop(page, 'link', 'Back to the CSPS website');
    await expect(
      page.getByText('Staff only. Customer orders are placed through the public site or Messenger.'),
    ).toBeVisible();
  });

  await test.step('Flow 1 step 1.7', async () => {
    await page.keyboard.press('Shift+Tab');
    await expectFocus(page, 'button', 'Sign In');
    await page.keyboard.press('Enter');
    await expect(email).toBeFocused();
    await expect(email).toHaveAttribute('aria-invalid', 'true');
    await expect(email).toHaveAccessibleDescription(/Enter your email\./);
  });

  await test.step('Flow 1 step 1.8', async () => {
    await page.keyboard.type(staff.email);
    await page.keyboard.press('Tab');
    await page.keyboard.type('Wrong#Guess2031');
    await tabTo(page, page.getByRole('button', { name: 'Sign In' }));
    await page.keyboard.press('Enter');
    await expect(page.getByRole('alert')).toContainText('Email or password is incorrect.');
    await expect(page.getByRole('alert')).toContainText('Check for typos, or ask your manager to reset your password.');
    await expect(password).toBeFocused();
  });

  const digit1 = page.getByRole('textbox', { name: 'Digit 1 of 6' });
  let cursor = 0;
  await test.step('Flow 1 step 1.9', async () => {
    await typeOver(page, staff.password);
    await tabTo(page, page.getByRole('button', { name: 'Sign In' }));
    await page.keyboard.press('Enter');
    await expect(page).toHaveTitle('Check your email · CSPS Admin');
    await expect(digit1).toBeFocused();
    await expect(page.getByRole('group', { name: 'Sign-in code' })).toBeVisible();
    await expectRequired(digit1);
    await expect(page.getByText("Didn't get it? Check your spam folder, or use Resend Code.")).toBeVisible();
  });

  await test.step('Flow 1 step 1.10', async () => {
    await expect(
      page.getByRole('status').filter({ hasText: /We sent a new code\. You can ask for another in \d+ seconds\./ }),
    ).toHaveCount(1);
  });

  await test.step('Flow 1 step 1.11', async () => {
    const mail = await latestEmail(request, staff.email, { subject: CODE_SUBJECT });
    cursor = mail.id;
    const wrong = Array.from(codeFromEmail(mail), (digit) => String((Number(digit) + 1) % 10)).join('');
    await page.keyboard.type(wrong.slice(0, 1));
    await expectFocus(page, 'textbox', 'Digit 2 of 6');
    await page.keyboard.type(wrong.slice(1));
    await tabTo(page, page.getByRole('button', { name: 'Verify Code' }));
    await page.keyboard.press('Enter');
    await expect(digit1).toBeFocused();
    await expect(digit1).toHaveValue('');
    await expect(digit1).toHaveAttribute('aria-invalid', 'true');
    await expect(digit1).toHaveAccessibleDescription(/That code isn't right\. Check the newest email and try again\./);
  });

  const resend = page.getByRole('button', { name: /^Resend (Code|code in \d+:\d\d)$/ });
  await test.step('Flow 1 step 1.12', async () => {
    await tabTo(page, resend);
    await expectFocus(page, 'button', /^Resend code in \d+:\d\d$/);
    await expect(resend).toBeDisabled();
    await expect(resend).not.toHaveAttribute('aria-live', /.+/);
    const resendCalls: string[] = [];
    const onRequest = (sent: Request): void => {
      if (sent.url().includes('/api/v1/auth/two-factor/resend')) resendCalls.push(sent.url());
    };
    page.on('request', onRequest);
    try {
      await page.keyboard.press('Enter');
      await expect(resend).toBeFocused();
      // A resend that went out would show as a request at once and reach the mailbox within seconds (the dispatcher wakes
      // when mail is queued), so both are watched for a while.
      await expectNoneFor(page, RESEND_WATCH_MS, async () => {
        const mail = await readEmails(request, { to: staff.email, after: cursor });
        return resendCalls.length + mail.length;
      });
    } finally {
      page.off('request', onRequest);
    }
  });

  await test.step('Flow 1 step 1.13', async () => {
    await expect(page.getByRole('status').filter({ hasText: 'You can ask for a new code now.' })).toHaveCount(1, {
      timeout: 90_000,
    });
    await expectFocus(page, 'button', 'Resend Code');
    await page.keyboard.press('Enter');
    await expect(
      page.getByRole('status').filter({ hasText: /We sent a new code\. You can ask for another in \d+ seconds\./ }),
    ).toHaveCount(1);
  });

  await test.step('Flow 1 step 1.14', async () => {
    const mail = await latestEmail(request, staff.email, { subject: CODE_SUBJECT, after: cursor });
    await tabTo(page, digit1, { back: true });
    await page.keyboard.type(codeFromEmail(mail));
    await tabTo(page, page.getByRole('button', { name: 'Verify Code' }));
    await page.keyboard.press('Enter');
    await expect(page.getByRole('searchbox', { name: 'Search', exact: true })).toBeVisible();
    await expect(page).toHaveTitle(/ · CSPS Admin$/);
    await firstTabAfterPageChange(
      page,
      '1.14',
      page.locator(
        'main a, main button, main input, main select, main textarea, nav a, nav button, header a, header button, header input',
      ),
    );
  });

  // The dev path of the record: the Component Showcase demos of the banner and the offline card.
  await test.step('Flow 1 step 1.15', async () => {
    await page.goto('/admin/components');
    const banner = page.getByRole('region', { name: /^A new version is available\./ }).first();
    await expect(banner).toBeVisible();
    await expect(banner).toContainText('Save your work first, then reload.');
    await tabTo(page, banner.getByRole('button', { name: 'Reload' }), { max: 600 });
    await expectFocus(page, 'button', 'Reload');
  });

  await test.step('Flow 1 step 1.16', async () => {
    const card = page.locator('[data-case="offline-card-rest"]');
    await expect(card.getByRole('heading', { name: "You're offline" })).toBeVisible();
    await expect(card).toContainText('Orders and payments need a connection. Try again when you have signal.');
    await tabTo(page, card.getByRole('button', { name: 'Try Again' }), { max: 200 });
    await expectFocus(page, 'button', 'Try Again');
  });

  await test.step('Flow 1 step 1.17', async () => {
    const card = page.locator('[data-case="offline-card-rest"]');
    await page.keyboard.press('Enter');
    await expect(card.getByRole('button', { name: 'Checking' })).toBeFocused();
    await expect(
      page.getByText('Still no signal. Check your mobile data or Wi-Fi, then try again.').first(),
    ).toBeAttached();
    await expectNoAxeViolations(page);
  });
});

test('@keyboard-flows Flow 2: forgot password', async ({ page, request, guard }) => {
  guard.expectStatus('/api/v1/auth/refresh', 401);
  // Step 2.10 opens the used link again; the check answers 404 and the page says the link has expired.
  guard.expectStatus('/api/v1/auth/password/reset/check', 404);
  const staff = await createStaff(request, 'Manager');
  const email = page.getByRole('textbox', { name: 'Email' });
  let link = '';

  await test.step('Flow 2 step 2.1', async () => {
    await page.goto('/admin/login');
    await tabTo(page, page.getByRole('link', { name: 'Forgot password?' }));
    await expectFocus(page, 'link', 'Forgot password?');
    await page.keyboard.press('Enter');
    await expect(page).toHaveTitle('Reset your password · CSPS Admin');
    await expect(page.getByRole('heading', { level: 1, name: 'Reset your password' })).toBeVisible();
    await expect(
      page.getByText("Enter the email you sign in with. We'll send you a link to set a new password."),
    ).toBeVisible();
    await firstTabAfterPageChange(page, '2.1', email);
  });

  await test.step('Flow 2 step 2.2', async () => {
    await expect(page.getByRole('form', { name: 'Reset your password' })).toBeVisible();
    await tabTo(page, email);
    await expectFocus(page, 'textbox', 'Email');
    await expectRequired(email);
    await nextStop(page, 'button', 'Send Reset Link');
    await nextStop(page, 'link', 'Back to sign in');
  });

  await test.step('Flow 2 step 2.3', async () => {
    await page.keyboard.press('Shift+Tab');
    await expectFocus(page, 'button', 'Send Reset Link');
    await page.keyboard.press('Enter');
    await expect(email).toBeFocused();
    await expect(email).toHaveAttribute('aria-invalid', 'true');
    await expect(email).toHaveAccessibleDescription(/Enter your email\./);
  });

  await test.step('Flow 2 step 2.4', async () => {
    await page.keyboard.type(staff.email);
    await tabTo(page, page.getByRole('button', { name: 'Send Reset Link' }));
    await page.keyboard.press('Enter');
    const heading = page.getByRole('heading', { level: 1, name: 'Check your email' });
    await expect(heading).toBeFocused();
    await expect(
      page.getByText(/If an account exists for .+, we sent a link to reset your password\. It works for 30 minutes\./),
    ).toBeVisible();
    await expect(
      page.getByText("Didn't get it? Check your spam folder. The email can take a few minutes."),
    ).toBeVisible();
  });

  await test.step('Flow 2 step 2.5', async () => {
    await tabTo(page, page.getByRole('button', { name: 'Use a Different Email' }));
    await expectFocus(page, 'button', 'Use a Different Email');
    await nextStop(page, 'link', 'Back to sign in');
    await page.keyboard.press('Shift+Tab');
    await page.keyboard.press('Enter');
    await expect(email).toBeFocused();
    await expectRequired(email);
  });

  await test.step('Flow 2 step 2.6', async () => {
    const mail = await latestEmail(request, staff.email, { subject: 'Reset your CSPS password' });
    const match = /https?:\/\/[^\s"'<>]+#token=[^\s"'<>]+/.exec(mail.text);
    link = match?.[0] ?? '';
    expect(link).not.toBe('');
    await page.goto(link);
    await expect(page.getByRole('heading', { level: 1, name: 'Set a new password' })).toBeVisible();
    await expect(page.getByRole('status').filter({ hasText: 'Link checked.' })).toHaveCount(1);
    await expect(page.getByText(/Choose a new password for .+\. You'll sign in again after this\./)).toBeVisible();
    await expect(page).toHaveTitle('Set a new password · CSPS Admin');
  });

  const newPassword = page.getByLabel('New password', { exact: true });
  const confirm = page.getByLabel('Confirm new password', { exact: true });
  await test.step('Flow 2 step 2.7', async () => {
    await tabTo(page, newPassword);
    await expectRequired(newPassword);
    await expect(newPassword).toHaveAccessibleDescription(
      /Use 8 to 64 characters with at least one number and one symbol\. Don't use your name or email\./,
    );
    await page.keyboard.type('ab1#');
    await expect(page.locator('[aria-live="polite"]').filter({ hasText: /^(Weak|Fair|Good|Strong)$/ })).toHaveCount(1);
    await nextStop(page, 'button', 'Show password');
    await expect(focused(page)).toHaveAttribute('aria-pressed', 'false');
    await page.keyboard.press('Tab');
    await expect(confirm).toBeFocused();
    await expectRequired(confirm);
    // The Confirm box has its own Show password button; the script lists it too (14 D-142).
    await page.keyboard.press('Tab');
    if (await hasFocus(page.getByRole('button', { name: 'Show password' }).nth(1))) {
      note('2.7', 'Confirm new password has its own Show password button after it');
      await page.keyboard.press('Tab');
    }
    await expectFocus(page, 'button', 'Save Password');
    await nextStop(page, 'link', 'Back to sign in');
  });

  await test.step('Flow 2 step 2.8', async () => {
    await tabTo(page, newPassword, { back: true });
    await typeOver(page, NEW_PASSWORD);
    await tabTo(page, confirm);
    await page.keyboard.type(`${NEW_PASSWORD}x`);
    await tabTo(page, page.getByRole('button', { name: 'Save Password' }));
    await page.keyboard.press('Enter');
    await expect(confirm).toBeFocused();
    await expect(confirm).toHaveAttribute('aria-invalid', 'true');
    await expect(confirm).toHaveAccessibleDescription(/Passwords don't match\./);
  });

  await test.step('Flow 2 step 2.9', async () => {
    await typeOver(page, NEW_PASSWORD);
    await tabTo(page, page.getByRole('button', { name: 'Save Password' }));
    await page.keyboard.press('Enter');
    await expect(page.getByRole('button', { name: 'Sign In' })).toBeVisible();
    await expect(page.getByText('Your password was changed. Sign in with your new password.')).toBeVisible();
  });

  await test.step('Flow 2 step 2.10', async () => {
    await page.goto(link);
    const heading = page.getByRole('heading', { level: 1, name: 'This link has expired' });
    await expect(heading).toBeFocused();
    await expect(
      page.getByText("Reset links work for 30 minutes and only once. Ask for a new one and we'll email it to you."),
    ).toBeVisible();
    await nextStop(page, 'link', 'Request a New Link');
    await nextStop(page, 'link', 'Back to sign in');
    await expectNoAxeViolations(page);
  });
});

test('@keyboard-flows Flow 3: create an order', async ({ page, request, guard }) => {
  await signedInManager(page, request, guard);
  const customer = `TEST ${uniqueWord()}`;
  const customerName = page.getByRole('textbox', { name: /^Customer name/ });
  let orderId = '';

  try {
    await test.step('Flow 3 step 3.1', async () => {
      const orders = page.getByRole('navigation', { name: 'Admin' }).getByRole('link', { name: /^Orders/ });
      await tabTo(page, orders);
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: 'Orders' })).toBeVisible();
      await tabTo(page, page.getByRole('link', { name: 'New Order' }));
      await expectFocus(page, 'link', 'New Order');
      await page.keyboard.press('Enter');
      await expect(page).toHaveTitle('New Order · CSPS Admin');
    });

    await test.step('Flow 3 step 3.2', async () => {
      await expect(page.getByRole('heading', { level: 1, name: 'New Order' })).toBeVisible();
      await expect(
        page.getByText(
          'Customer, dates, images and items. Payments, discounts and expenses are added on the order page after saving.',
        ),
      ).toBeVisible();
      await expect(page.getByRole('main').getByRole('link', { name: 'Orders' })).toBeVisible();
    });

    await test.step('Flow 3 step 3.3', async () => {
      await tabTo(page, customerName);
      await expectRequired(customerName);
      await nextStop(page, 'textbox', /^Team \/ organization/);
      await expect(focused(page)).toHaveAccessibleDescription(/Shown as the order title/);
      await nextStop(page, 'textbox', /^Contact number/);
      await expectRequired(focused(page));
      await nextStop(page, 'textbox', /^Email/);
      await nextStop(page, 'textbox', /^Address \(optional\)/);
      note('3.3', 'Address (optional) is a one-line field');
    });

    await test.step('Flow 3 step 3.4', async () => {
      await tabTo(page, page.getByLabel(/^Order date/));
      await expectRequired(page.getByLabel(/^Order date/));
      await tabTo(page, page.getByLabel(/^Due date/));
      await expectRequired(page.getByLabel(/^Due date/));
      await tabTo(page, page.getByRole('combobox', { name: /^Status/ }));
      await expect(focused(page)).toHaveAccessibleDescription(/Completed and Cancelled are set on the order page\./);
      await tabTo(page, page.getByRole('textbox', { name: /^Notes/ }));
      await expect(focused(page)).toHaveJSProperty('tagName', 'TEXTAREA');
    });

    await test.step('Flow 3 step 3.5', async () => {
      await tabTo(page, page.getByRole('button', { name: 'Save Order' }));
      await page.keyboard.press('Enter');
      await expect(customerName).toBeFocused();
      await expect(customerName).toHaveAttribute('aria-invalid', 'true');
      await expect(customerName).toHaveAccessibleDescription(/Enter the customer's name\./);
      await expect(page.getByText('Enter a contact number.')).toBeVisible();
    });

    await test.step('Flow 3 step 3.6', async () => {
      await page.keyboard.type(customer);
      await tabTo(page, page.getByRole('textbox', { name: /^Contact number/ }));
      await page.keyboard.type('0917 000 0000');
      await tabTo(page, page.getByLabel(/^Due date/));
      await typeDate(page, manilaDate(5));
      await tabTo(page, page.getByRole('button', { name: 'Add Item' }).first());
      await expectFocus(page, 'button', 'Add Item');
      // The form opens with one empty row, so Add Item makes Item 2; it is removed again by keyboard and Item 1 filled.
      const row = page.getByRole('group', { name: 'Item 1' });
      await expect(row).toBeVisible();
      await page.keyboard.press('Enter');
      const second = page.getByRole('group', { name: 'Item 2' });
      await expect(second).toBeVisible();
      note('3.6', 'the form opens with one empty item row, so Add Item makes Item 2 (removed again by keyboard)');
      await tabTo(page, second.getByRole('button', { name: 'Remove item 2' }));
      await page.keyboard.press('Enter');
      await expect(second).toHaveCount(0);
      await expect.poll(() => page.evaluate<boolean>('document.activeElement !== document.body')).toBe(true);
      await tabTo(page, row.getByRole('combobox', { name: /^Product type/ }), { back: true });
      await page.keyboard.type('Basketball Jersey');
      await nextStop(page, 'textbox', /^Description/);
      await expectRequired(focused(page));
      await page.keyboard.type('TEST jersey');
      await nextStop(page, 'textbox', /^Size \/ variant/);
      await page.keyboard.press('Tab');
      await expectFocus(page, 'textbox', /^Qty/);
      await typeOver(page, '2');
      await page.keyboard.press('Tab');
      await expectFocus(page, 'textbox', /^Unit price/);
      await typeOver(page, '500');
      await nextStop(page, 'button', 'Remove item 1');
      await expect(page.getByText('Items subtotal').first()).toBeVisible();
      note('3.6', 'no Preview mark is shown beside Items subtotal');
    });

    await test.step('Flow 3 step 3.7', async () => {
      await tabTo(page, page.getByRole('textbox', { name: /^Notes/ }), { back: true });
      await page.keyboard.type('abc');
      const cancel = page.getByRole('button', { name: 'Cancel' });
      await tabTo(page, cancel);
      await page.keyboard.press('Enter');
      const dialog = page.getByRole('dialog', { name: 'Discard changes?' });
      await expect(dialog).toContainText(
        "Your changes to this order haven't been saved. If you leave now, they're lost.",
      );
      await expectFocus(page, 'button', 'Keep Editing');
      for (let press = 0; press < 4; press += 1) {
        await page.keyboard.press('Tab');
        await expectFocusInside(dialog);
      }
      await tabTo(page, dialog.getByRole('button', { name: 'Keep Editing' }));
      await page.keyboard.press('Enter');
      await expect(dialog).toHaveCount(0);
      await expect(cancel).toBeFocused();
    });

    await test.step('Flow 3 step 3.8', async () => {
      await tabTo(page, page.getByRole('button', { name: 'Save Order' }));
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: /^ORD-\d{4}-\d{4,}$/ })).toBeVisible();
      orderId = /\/admin\/orders\/([0-9a-f-]{36})$/.exec(page.url())?.[1] ?? '';
      await expect(page.getByText('Order saved').first()).toBeVisible();
      const items = page.getByRole('tab', { name: /^Items/ });
      await expect(items).toHaveAttribute('aria-selected', 'true');
      // Refunds is a fifth tab only when the order has refunds or is overpaid.
      await expect(page.getByRole('tab')).toHaveCount(4);
      note('3.8', 'a new order has four tabs (Items, Payments, Discounts, Expenses), so Items is 1 of 4');
      await expectNoAxeViolations(page);
    });
  } finally {
    if (orderId !== '') {
      await deleteOrderQuietly(page, orderId);
    }
  }
});

test('@keyboard-flows Flow 4: record a payment', async ({ page, request, guard }) => {
  await signedInManager(page, request, guard);
  const customer = `TEST ${uniqueWord()}`;
  const number = `ORD-2085-${randomUUID().replaceAll('-', '').slice(0, 6).toUpperCase()}`;
  const id = await createOrder(request, {
    number,
    customerName: customer,
    contactNumber: '0917 000 0000',
    dueDate: manilaDate(5),
    items: [{ productTypeId: BASKETBALL_JERSEY_ID, description: 'TEST jersey', quantity: 2, unitPrice: 500 }],
  });

  try {
    await page.goto(`/admin/orders/${id}`);
    await expect(page.getByRole('heading', { level: 1, name: number })).toBeVisible();
    const addPayment = page.getByRole('button', { name: 'Add Payment' });
    const dialog = page.getByRole('dialog', { name: 'Add Payment' });
    const amount = dialog.getByRole('textbox', { name: /^Amount/ });

    await test.step('Flow 4 step 4.1', async () => {
      await tabTo(page, page.getByRole('tab', { selected: true }));
      for (let press = 0; press < 5 && !(await hasFocus(page.getByRole('tab', { name: /^Payments/ }))); press += 1) {
        await page.keyboard.press('ArrowRight');
      }
      await expectFocus(page, 'tab', /^Payments/);
      await expect(focused(page)).toHaveAttribute('aria-selected', 'true');
      await expect(page.locator('[role="tab"][tabindex="0"]')).toHaveCount(1);
      await expect(page.getByText(/^Downpayments and settlements\./).first()).toBeVisible();
    });

    await test.step('Flow 4 step 4.2', async () => {
      await tabTo(page, addPayment);
      await expectFocus(page, 'button', 'Add Payment');
      await page.keyboard.press('Enter');
      await expect(dialog).toBeVisible();
      await expect(dialog).toHaveAccessibleDescription(new RegExp(`${number}.*${customer}|${customer}.*${number}`));
      await expect(dialog.getByLabel(/^Date/)).toBeFocused();
    });

    await test.step('Flow 4 step 4.3', async () => {
      // A native date field takes one Tab per part (month, day, year) before the next field.
      await tabTo(page, amount, { max: 4 });
      await expectFocus(page, 'textbox', /^Amount/);
      await expect(focused(page)).toHaveAccessibleDescription(/Balance due:/);
      await nextStop(page, 'combobox', /^Method/);
      await nextStop(page, 'textbox', /^Reference no\./);
      await nextStop(page, 'combobox', /^Received by/);
      await expect(focused(page)).toHaveAccessibleDescription(/The staff member who took the money\./);
      await nextStop(page, 'textbox', /^Notes/);
      await nextStop(page, 'button', 'Cancel');
      await nextStop(page, 'button', 'Save Payment');
      await nextStop(page, 'button', /^Close/);
      await page.keyboard.press('Tab');
      await expect(dialog.getByLabel(/^Date/)).toBeFocused();
    });

    await test.step('Flow 4 step 4.4', async () => {
      await tabTo(page, dialog.getByRole('button', { name: 'Save Payment' }));
      await page.keyboard.press('Enter');
      await expect(amount).toBeFocused();
      await expect(amount).toHaveAttribute('aria-invalid', 'true');
      await expect(amount).toHaveAccessibleDescription(/Enter the amount\./);
      await expect(dialog.getByText('Choose a payment method.')).toBeVisible();
    });

    await test.step('Flow 4 step 4.5', async () => {
      await page.keyboard.type('99999');
      await page.keyboard.press('Tab');
      await page.keyboard.type('Cash');
      await tabTo(page, dialog.getByRole('button', { name: 'Save Payment' }));
      await page.keyboard.press('Enter');
      await expect(amount).toBeFocused();
      await expect(amount).toHaveAccessibleDescription(/This is more than the balance\. Enter .+ or less\./);
    });

    await test.step('Flow 4 step 4.6', async () => {
      await typeOver(page, '300');
      await tabTo(page, dialog.getByRole('button', { name: 'Save Payment' }));
      await page.keyboard.press('Enter');
      await expect(dialog).toHaveCount(0);
      await expect(addPayment).toBeFocused();
      await expect(page.getByText('Payment added').first()).toBeVisible();
      await expect(page.getByText(/Balance now ₱/).first()).toBeVisible();
    });

    await test.step('Flow 4 step 4.7', async () => {
      await page.keyboard.press('Enter');
      await expect(dialog).toBeVisible();
      await tabTo(page, dialog.getByRole('textbox', { name: /^Reference no\./ }));
      await page.keyboard.type('abc');
      await page.keyboard.press('Escape');
      const discard = page.getByRole('dialog', { name: 'Discard changes?' });
      await expect(discard).toContainText(
        "What you typed in this window hasn't been saved. If you close it now, it's lost.",
      );
      await expectFocus(page, 'button', 'Keep Editing');
      await tabTo(page, discard.getByRole('button', { name: 'Discard Changes' }));
      await page.keyboard.press('Enter');
      await expect(discard).toHaveCount(0);
      await expect(dialog).toHaveCount(0);
      await expect(addPayment).toBeFocused();
    });

    await test.step('Flow 4 step 4.8', async () => {
      await tabTo(page, page.getByRole('button', { name: /^Delete payment of ₱300\.00, / }));
      await page.keyboard.press('Enter');
      const confirm = page.getByRole('dialog', { name: 'Delete payment of ₱300.00?' });
      await expect(confirm).toContainText(
        new RegExp(`This removes it from ${number} and updates the totals right away\\.`),
      );
      await expectFocus(page, 'button', 'Cancel');
      await tabTo(page, confirm.getByRole('button', { name: 'Delete Payment' }));
      await page.keyboard.press('Enter');
      await expect(confirm).toHaveCount(0);
      await expect(page.getByText('Payment deleted').first()).toBeVisible();
      await expect.poll(() => page.evaluate<boolean>('document.activeElement !== document.body')).toBe(true);
    });

    await test.step('Flow 4 step 4.9', async () => {
      await tabTo(page, page.getByRole('button', { name: 'Delete Order', exact: true }), { back: true, max: 120 });
      await page.keyboard.press('Enter');
      const confirm = page.getByRole('dialog', { name: `Delete ${number}?` });
      await expect(confirm).toContainText('hidden from every list and total');
      await expect(confirm).toContainText('A Manager can restore it.');
      await expectFocus(page, 'button', 'Cancel');
      await tabTo(page, confirm.getByRole('button', { name: 'Delete Order' }));
      await page.keyboard.press('Enter');
      await expect(page).toHaveURL(/\/admin\/orders$/);
      await expect(page.getByText('A Manager can restore it from Deleted Orders.').first()).toBeVisible();
    });

    await test.step('Flow 4 step 4.10', async () => {
      await tabTo(page, page.getByRole('link', { name: 'Deleted Orders' }));
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: 'Deleted Orders' })).toBeVisible();
      await tabTo(page, page.getByRole('button', { name: `Delete order ${number} permanently` }), { max: 400 });
      await page.keyboard.press('Enter');
      const confirm = page.getByRole('dialog', { name: `Delete ${number} permanently?` });
      await expect(confirm.getByRole('button', { name: 'Cancel' })).toBeVisible();
      // The dialog asks for the order number before the button works; the script says so (14 D-142).
      const typed = confirm.getByRole('textbox');
      await expect(typed).toBeFocused();
      note(
        '4.10',
        `focus starts in a box that asks for the order number ("${(await typed.getAttribute('aria-label')) ?? ''}")`,
      );
      await page.keyboard.type(number);
      await tabTo(page, confirm.getByRole('button', { name: 'Delete Order Permanently' }));
      await page.keyboard.press('Enter');
      await expect(page.getByText('Order permanently deleted').first()).toBeVisible();
      await expectNoAxeViolations(page);
    });
  } finally {
    await removeOrderQuietly(page, id, number);
  }
});

test('@keyboard-flows Flow 5: add an expense', async ({ page, request, guard }) => {
  await signedInManager(page, request, guard);
  const description = `TEST ${uniqueWord()}`;
  const dialog = page.getByRole('dialog', { name: 'Add Expense' });
  const addExpense = page.getByRole('button', { name: 'Add Expense' }).first();

  try {
    await test.step('Flow 5 step 5.1', async () => {
      const link = page.getByRole('navigation', { name: 'Admin' }).getByRole('link', { name: /^Company Expenses/ });
      await tabTo(page, link);
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: 'Company Expenses' })).toBeVisible();
      await expect(
        page.getByText(
          'General business costs like rent, bills, payroll and supplies. Costs for a specific order go inside that order.',
        ),
      ).toBeVisible();
      // A fresh database has no expenses yet, so the table shows from step 5.6 on.
      await expect(
        page
          .getByRole('table', { name: 'Company expenses' })
          .or(page.getByRole('heading', { name: 'No expenses recorded' })),
      ).toBeVisible();
    });

    await test.step('Flow 5 step 5.2', async () => {
      await tabTo(page, addExpense);
      await page.keyboard.press('Enter');
      await expect(dialog).toHaveAccessibleDescription(/A general business cost, not tied to any order\./);
      await expect(dialog.getByLabel(/^Date/)).toBeFocused();
      await expectRequired(dialog.getByLabel(/^Date/));
    });

    await test.step('Flow 5 step 5.3', async () => {
      await expect(dialog.getByLabel(/^Date/)).toHaveAccessibleDescription(
        /Up to 30 days ahead is fine for a cost you'll pay soon\./,
      );
      await tabTo(page, dialog.getByRole('combobox', { name: /^Category/ }), { max: 4 });
      await expectFocus(page, 'combobox', /^Category/);
      await nextStop(page, 'textbox', /^Description/);
      await nextStop(page, 'textbox', /^Amount/);
      await nextStop(page, 'combobox', /^Paid by/);
      await expect(focused(page)).toHaveAccessibleDescription(/The staff member whose money paid for this\./);
      await nextStop(page, 'textbox', /^Notes/);
      await expect(focused(page)).toHaveAccessibleDescription(
        /Optional\. Shown only here\. Search doesn't look in notes\./,
      );
      await nextStop(page, 'button', 'Cancel');
      await nextStop(page, 'button', 'Save Expense');
      await nextStop(page, 'button', /^Close/);
      await page.keyboard.press('Tab');
      const date = dialog.getByLabel(/^Date/);
      if (!(await hasFocus(date))) {
        // An extra stop between Close and Date: noted with what it is, and it must stay inside the dialog.
        await expectFocusInside(dialog);
        const stop = focused(page);
        const tag = String(
          await (await stop.elementHandle()).getProperty('tagName').then((value) => value.jsonValue()),
        );
        note(
          '5.3',
          `an extra Tab stop between Close and Date: ${tag}, class "${(await stop.getAttribute('class')) ?? ''}", tabindex "${(await stop.getAttribute('tabindex')) ?? ''}"`,
        );
        await tabTo(page, date, { max: 3 });
      }
    });

    await test.step('Flow 5 step 5.4', async () => {
      await tabTo(page, dialog.getByRole('button', { name: 'Save Expense' }));
      await page.keyboard.press('Enter');
      const category = dialog.getByRole('combobox', { name: /^Category/ });
      await expect(category).toBeFocused();
      await expect(category).toHaveAttribute('aria-invalid', 'true');
      await expect(category).toHaveAccessibleDescription(/Choose a category\./);
      await expect(dialog.getByText('Add a short description so others know what this was for.')).toBeVisible();
    });

    await test.step('Flow 5 step 5.5', async () => {
      await page.keyboard.type('Supplies');
      await page.keyboard.press('Tab');
      await page.keyboard.type(description);
      await page.keyboard.press('Tab');
      await typeOver(page, '640');
      await tabTo(page, dialog.getByRole('button', { name: 'Save Expense' }));
      await page.keyboard.press('Enter');
      await expect(dialog).toHaveCount(0);
      await expect(addExpense).toBeFocused();
      await expect(page.getByText('Expense added').first()).toBeVisible();
      await expect(page.getByText(/₱640\.00/).first()).toBeVisible();
    });

    const remove = page.getByRole('button', { name: new RegExp(`^Delete ${description}, \\w{3} \\d{1,2}, \\d{4}$`) });
    await test.step('Flow 5 step 5.6', async () => {
      await tabTo(page, page.getByRole('button', { name: new RegExp(`^Edit ${description}, `) }), { max: 200 });
      await page.keyboard.press('Tab');
      await expect(remove).toBeFocused();
      const table = page.getByRole('table', { name: 'Company expenses' });
      for (const column of ['Date', 'Category', 'Description', 'Amount', 'Paid by', 'Recorded by', 'Actions']) {
        await expect(table.getByRole('columnheader', { name: column })).toHaveCount(1);
      }
    });

    await test.step('Flow 5 step 5.7', async () => {
      await page.keyboard.press('Enter');
      const confirm = page.getByRole('dialog', { name: `Delete “${description}” (₱640.00)?` });
      await expect(confirm).toContainText(
        "It won't count in the expense list, totals or the payer's balance. You can restore it later from Deleted Expenses.",
      );
      await expectFocus(page, 'button', 'Cancel');
      await tabTo(page, confirm.getByRole('button', { name: 'Delete Expense' }));
      await page.keyboard.press('Enter');
      await expect(confirm).toHaveCount(0);
      await expect(page.getByText('Expense deleted').first()).toBeVisible();
      await expect.poll(() => page.evaluate<boolean>('document.activeElement !== document.body')).toBe(true);
    });

    await test.step('Flow 5 step 5.8', async () => {
      await tabTo(page, page.getByRole('link', { name: 'Deleted Expenses' }), { back: true, max: 200 });
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: 'Deleted Expenses' })).toBeVisible();
      await expect(page.getByText('Manager only').first()).toBeVisible();
      await tabTo(page, page.getByRole('button', { name: new RegExp(`^Delete ${description}, .*permanently`) }), {
        max: 400,
      });
      await page.keyboard.press('Enter');
      const confirm = page.getByRole('dialog', { name: `Delete “${description}” (₱640.00) permanently?` });
      await expect(confirm).toContainText('This removes the expense for good.');
      await tabTo(page, confirm.getByRole('button', { name: 'Delete Permanently' }));
      await page.keyboard.press('Enter');
      await expect(page.getByText('Expense permanently deleted').first()).toBeVisible();
      await expectNoAxeViolations(page);
    });
  } finally {
    await deleteExpenseQuietly(page, description);
  }
});

test('@keyboard-flows Flow 6: Get a Quote with photos at 390 px', async ({ page, request, guard }) => {
  await page.setViewportSize(PHONE);
  await withSiteContentLock(async () => {
    await seedDemoSiteContent(request);
    const form = page.getByRole('form', { name: 'Inquiry form' });
    const name = form.getByRole('textbox', { name: /^Your name/ });
    const photoA = await drawJpeg(page, 'kit-front.jpg', 20, 600, 400);
    const photoB = await drawJpeg(page, 'kit-back.jpg', 200, 600, 400);

    await test.step('Flow 6 step 6.1', async () => {
      await page.goto('/');
      await tabTo(page, page.getByRole('button', { name: 'Menu' }));
      await page.keyboard.press('Enter');
      await tabTo(page, page.getByRole('navigation', { name: 'Mobile' }).getByRole('link', { name: 'Contact' }));
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: "Let's build your kit." })).toBeVisible();
      await expect(page.getByText('Get a quote', { exact: true })).toBeVisible();
      await expect(page.locator('nav[aria-label="Main"] [aria-current="page"]')).toHaveText('Contact');
    });

    await test.step('Flow 6 step 6.2', async () => {
      await expect(page.getByRole('heading', { level: 2, name: 'Inquiry form' })).toBeVisible();
      await expect(page.getByText('Fields marked * are required.')).toBeVisible();
      await expect(form).toBeVisible();
    });

    await test.step('Flow 6 step 6.3', async () => {
      await tabTo(page, name);
      await expectRequired(name);
      await nextStop(page, 'textbox', /^Team \/ organization/);
      await nextStop(page, 'textbox', /^Contact number/);
      await expect(focused(page)).toHaveAccessibleDescription(/We'll text or call about your mockup\./);
      await nextStop(page, 'textbox', /^Email/);
      await nextStop(page, 'combobox', /^Product type/);
      await nextStop(page, 'combobox', /^Quantity \(estimate\)/);
      await nextStop(page, 'textbox', /^Message/);
      await expect(focused(page)).toHaveJSProperty('tagName', 'TEXTAREA');
    });

    const choose = form.getByRole('button', { name: 'Choose Photos' });
    await test.step('Flow 6 step 6.4', async () => {
      await expect(form.getByRole('group', { name: 'Reference photos (optional)' })).toBeVisible();
      await tabTo(page, choose);
      await expect(
        form.getByText('JPG, PNG, WebP or HEIC photos, up to 10 MB each, up to 5.', { exact: false }),
      ).toBeVisible();
      // Linked with aria-describedby (14 D-143), so a screen reader reads the rules line with the button.
      await expect(choose).toHaveAccessibleDescription(/^JPG, PNG, WebP or HEIC photos, up to 10 MB each, up to 5\./);
      const chooser = page.waitForEvent('filechooser');
      await page.keyboard.press('Enter');
      await (await chooser).setFiles([photoA, photoB]);
    });

    const list = form.getByRole('list', { name: 'Photos to send' });
    await test.step('Flow 6 step 6.5', async () => {
      await expect(list.getByRole('listitem')).toHaveCount(2);
      await expectFocus(page, 'button', /^Remove kit-front\.jpg/);
      await expect(form.getByText('2 of 5 photos')).toBeVisible();
      // Take Photo and Choose Photos show only where hover is none; a PC window shows the drop zone's browse button.
      note(
        '6.5',
        'Take Photo and Choose Photos show on touch screens only; the narrow PC window shows the drop zone with a "browse" button',
      );
      const browse = form.getByRole('button', { name: 'browse' });
      await expect(browse).toBeVisible();
      // Linked with aria-describedby (14 D-146), so a screen reader reads the rules line with the button.
      await expect(browse).toHaveAccessibleDescription(/^JPG, PNG, WebP or HEIC photos, up to 10 MB each, up to 5\./);
    });

    await test.step('Flow 6 step 6.6', async () => {
      await page.keyboard.press('Enter');
      await expect(list.getByRole('listitem')).toHaveCount(1);
      await expectFocus(page, 'button', /^Remove kit-back\.jpg/);
    });

    await test.step('Flow 6 step 6.7', async () => {
      // After the first pick a PC window adds more photos through the drop zone's browse button (see 6.5).
      await tabTo(page, form.getByRole('button', { name: 'browse' }));
      const chooser = page.waitForEvent('filechooser');
      await page.keyboard.press('Enter');
      await (
        await chooser
      ).setFiles([{ name: 'notes.txt', mimeType: 'text/plain', buffer: Buffer.from('not a photo') }]);
      await expect(
        page.getByRole('alert').filter({
          hasText: /notes\.txt isn't a photo we can take\. Use JPG, PNG, WebP or HEIC, or send it on Messenger\./,
        }),
      ).toHaveCount(1);
      await expect(list.getByRole('listitem')).toHaveCount(1);
    });

    const send = form.getByRole('button', { name: /^(Send Inquiry|Sending)$/ });
    await test.step('Flow 6 step 6.8', async () => {
      await tabTo(page, form.getByRole('link', { name: 'Privacy Policy' }));
      await expect(form).toContainText(
        "We use your details only to reply to this request and prepare your quote. We keep requests that don't become orders for 6 months. See our",
      );
      await nextStop(page, 'button', 'Send Inquiry');
    });

    await test.step('Flow 6 step 6.9', async () => {
      await page.keyboard.press('Enter');
      await expect(name).toBeFocused();
      await expect(name).toHaveAttribute('aria-invalid', 'true');
      await expect(name).toHaveAccessibleDescription(/Enter your name\./);
      await expect(form.getByText(/^Enter a mobile number/)).toBeVisible();
    });

    await test.step('Flow 6 step 6.10', async () => {
      // Both allowances end with this step, so a failed load in 6.11 and 6.12 (online) is a finding again.
      const endQuoteFailure = guard.expectFailure('/api/v1/public/quote-requests');
      await page.keyboard.type(`TEST Quote ${uniqueWord()}`);
      await tabTo(page, form.getByRole('textbox', { name: /^Contact number/ }));
      await page.keyboard.type(freshMobile());
      await tabTo(page, send);
      // The first Send loads the send code; offline those loads fail and the form shows its alert. 6.11 loads them online.
      const endAssetFailure = guard.expectFailure('/assets/');
      await page.context().setOffline(true);
      try {
        await page.keyboard.press('Enter');
        await expect(
          page.getByRole('alert').filter({
            hasText:
              /Couldn't send your inquiry\. Check your internet connection and try again\.|We're not sure your inquiry went through\. Press Send Inquiry again\./,
          }),
        ).toHaveCount(1, { timeout: 30_000 });
        await expect(send).toHaveText('Send Inquiry');
        await expect(name).toHaveValue(/^TEST Quote /);
      } finally {
        await page.context().setOffline(false);
      }
      await page.waitForFunction('navigator.onLine');
      // peek() lets every offline failure reach the guard before the allowances end.
      await guard.peek();
      endQuoteFailure();
      endAssetFailure();
    });

    await test.step('Flow 6 step 6.11', async () => {
      await withPhotoHost(async () => {
        await tabTo(page, send);
        await page.keyboard.press('Enter');
        const sent = page.getByRole('heading', { level: 2, name: 'Inquiry sent' });
        await expect(sent).toBeFocused({ timeout: 60_000 });
      });
      await expect(
        page.getByText("Thanks! We'll message you with a mockup and quote, usually the same day."),
      ).toBeVisible();
      await expect(page.getByText("We'll message you soon.")).toHaveCount(1);
    });

    await test.step('Flow 6 step 6.12', async () => {
      await tabTo(page, page.getByRole('button', { name: 'Send Another' }));
      await page.keyboard.press('Enter');
      await expect(name).toBeFocused();
      await expect(name).toHaveValue('');
      await expectNoAxeViolations(page);
    });
  });
});

test('@keyboard-flows Flow 7: gallery and lightbox', async ({ page, request }) => {
  await withSiteContentLock(async () => {
    await seedDemoSiteContent(request);
    const toolbar = page.getByRole('toolbar', { name: 'Filter by category' });
    const viewer = page.getByRole('dialog', { name: 'Gallery image viewer' });
    const tiles = page.getByRole('main').getByRole('button', { name: /^Open / });
    let total = 0;

    await test.step('Flow 7 step 7.1', async () => {
      await page.goto('/');
      await tabTo(page, page.getByRole('navigation', { name: 'Main' }).getByRole('link', { name: 'Gallery' }));
      await page.keyboard.press('Enter');
      await expect(page.getByRole('heading', { level: 1, name: 'Worn on court & road.' })).toBeVisible();
      await expect(
        page.getByText(
          'Real orders from barangay leagues, school teams, riding clubs and offices. Tap any piece to see it up close.',
        ),
      ).toBeVisible();
      await expect(page.locator('nav[aria-label="Main"] [aria-current="page"]')).toHaveText('Gallery');
      await expect(tiles.first()).toBeVisible();
      total = await tiles.count();
    });

    await test.step('Flow 7 step 7.2', async () => {
      await tabTo(page, toolbar.getByRole('button', { pressed: true }));
      await expectFocus(page, 'button', /^All \d+ items?$/);
      await expect(toolbar.locator('button[tabindex="0"]')).toHaveCount(1);
      const pills = toolbar.getByRole('button');
      const count = await pills.count();
      await page.keyboard.press('ArrowRight');
      await expect(pills.nth(1)).toBeFocused();
      await page.keyboard.press('ArrowLeft');
      await expect(pills.nth(0)).toBeFocused();
      await page.keyboard.press('ArrowLeft');
      await expect(pills.nth(count - 1)).toBeFocused();
      await page.keyboard.press('ArrowRight');
      await expect(pills.nth(0)).toBeFocused();
      await page.keyboard.press('End');
      await expect(pills.nth(count - 1)).toBeFocused();
      await page.keyboard.press('Home');
      await expect(pills.nth(0)).toBeFocused();
    });

    await test.step('Flow 7 step 7.3', async () => {
      await page.keyboard.press('ArrowRight');
      const pill = focused(page);
      await page.keyboard.press('Enter');
      await expect(page.getByRole('status').filter({ hasText: /^Showing \d+ items?$/ })).toHaveCount(1);
      await expect(pill).toHaveAttribute('aria-pressed', 'true');
      await expect(pill).toBeFocused();
      await page.keyboard.press('Home');
      await page.keyboard.press('Space');
      await expect(toolbar.getByRole('button', { name: /^All / })).toHaveAttribute('aria-pressed', 'true');
      await expect(tiles).toHaveCount(total);
    });

    await test.step('Flow 7 step 7.4', async () => {
      await tabTo(page, tiles.first());
      await expectFocus(page, 'button', /^Open .+, .+$/);
      await page.keyboard.press('Enter');
      await expect(viewer).toBeVisible();
      await expectFocus(page, 'button', 'Close viewer');
      await expect(viewer.getByText(new RegExp(`^Item 1 of ${String(total)}`)).first()).toBeAttached();
      await expect(viewer.getByRole('img').first()).toHaveAccessibleName(/work/);
    });

    await test.step('Flow 7 step 7.5', async () => {
      const position = viewer.getByRole('status');
      await page.keyboard.press('ArrowRight');
      await expect(position).toContainText(new RegExp(`Item 2 of ${String(total)}`));
      await page.keyboard.press('ArrowLeft');
      await expect(position).toContainText(new RegExp(`Item 1 of ${String(total)}`));
      await page.keyboard.press('ArrowLeft');
      await expect(position).toContainText(new RegExp(`Item ${String(total)} of ${String(total)}`));
      await page.keyboard.press('ArrowRight');
      await expect(position).toContainText(new RegExp(`Item 1 of ${String(total)}`));
    });

    await test.step('Flow 7 step 7.6', async () => {
      await tabTo(page, viewer.getByRole('button', { name: 'Close viewer' }), { back: true });
      await nextStop(page, 'button', 'Previous image');
      await nextStop(page, 'button', 'Next image');
      await nextStop(page, 'button', /^Show photo 1 of \d+$/);
      await expect(focused(page)).toHaveAttribute('aria-current', 'true');
      await tabTo(page, viewer.getByRole('link', { name: 'Get a quote for something like this' }));
      await nextStop(page, 'button', 'Close viewer');
    });

    // 7.8 runs before 7.7, while the viewer is still wide and on the first item, which has several photos.
    await test.step('Flow 7 step 7.8', async () => {
      const thumb = viewer.getByRole('button', { name: /^Show photo 2 of \d+$/ });
      await tabTo(page, thumb);
      await page.keyboard.press('Enter');
      await expect(viewer.getByRole('status')).toContainText(/Photo 2 of \d+/);
      await expect(thumb).toHaveAttribute('aria-current', 'true');
      await expect(viewer.getByRole('img').first()).toHaveAccessibleName(/photo 2 of \d+/);
    });

    await test.step('Flow 7 step 7.7', async () => {
      await page.setViewportSize(PHONE);
      await expect(viewer.getByRole('button', { name: 'Next image' })).toHaveCount(1);
      await expect(viewer.getByRole('button', { name: 'Previous image' })).toHaveCount(1);
      await tabTo(page, viewer.getByRole('button', { name: 'Close viewer' }));
      await nextStop(page, 'button', 'Previous image');
      await nextStop(page, 'button', 'Next image');
      await page.keyboard.press('Enter');
      await expect(viewer.getByRole('status')).toContainText(new RegExp(`Item 2 of ${String(total)}`));
    });

    await test.step('Flow 7 step 7.9', async () => {
      await page.keyboard.press('Escape');
      await expect(viewer).toHaveCount(0);
      await expect(tiles.nth(1)).toBeFocused();
      await page.setViewportSize({ width: 1280, height: 720 });
    });

    await test.step('Flow 7 step 7.10', async () => {
      const line = ((await tiles.nth(1).getAttribute('aria-label')) ?? '').split(', ').at(-1) ?? '';
      await page.keyboard.press('Enter');
      await expect(viewer).toBeVisible();
      await tabTo(page, viewer.getByRole('link', { name: 'Get a quote for something like this' }));
      await page.keyboard.press('Enter');
      await expect(page).toHaveURL(/\/contact/);
      const product = page.getByRole('combobox', { name: /^Product type/ });
      await expect(product.locator('option:checked')).toContainText(line);
    });

    // The gallery shows 24 items before Show More; the demo has four, so this step repeats them to 30 in the answer.
    await test.step('Flow 7 step 7.11', async () => {
      await page.route('**/api/v1/public/gallery', async (route) => {
        const answer = await route.fetch();
        const body = (await answer.json()) as { items: { id: string }[]; total: number | string };
        const items = Array.from({ length: 30 }, (_, index) => {
          const item = body.items[index % body.items.length];
          return { ...item, id: randomUUID() };
        });
        await route.fulfill({ response: answer, json: { ...body, items, total: items.length } });
      });
      await page.goto('/gallery');
      await expect(tiles).toHaveCount(24);
      const more = page.getByRole('button', { name: 'Show More Photos' });
      await tabTo(page, more, { max: 80 });
      await page.keyboard.press('Enter');
      await expect(tiles).toHaveCount(30);
      await expect(tiles.nth(24)).toBeFocused();
      await expectFocus(page, 'button', /^Open .+, .+$/);
      await expectNoAxeViolations(page);
    });
  });
});

test('@keyboard-flows Flow 8: quote inbox to order', async ({ page, request, guard }) => {
  const word = uniqueWord();
  const customer = `TEST Quote ${word}`;
  const photo = await drawJpeg(page, 'kit.jpg', 120, 600, 400);
  const id = await withPhotoHost(async () =>
    createQuoteRequest(request, {
      customerName: customer,
      contactNumber: freshMobile(),
      declaredPhotos: ['kit.jpg'],
      photos: [photo],
    }),
  );
  await signedInManager(page, request, guard);
  const changeStatus = page.getByRole('button', { name: 'Change Status' });

  await test.step('Flow 8 step 8.1', async () => {
    await tabTo(page, page.getByRole('navigation', { name: 'Admin' }).getByRole('link', { name: /^Quote Requests/ }));
    await page.keyboard.press('Enter');
    await expect(page.getByRole('heading', { level: 1, name: 'Quote Requests' })).toBeVisible();
    await expect(page.getByText('Requests sent from the Get a Quote form on the website.')).toBeVisible();
  });

  await test.step('Flow 8 step 8.2', async () => {
    const toolbar = page.getByRole('toolbar', { name: 'Show' });
    await tabTo(page, toolbar.getByRole('button', { pressed: true }));
    await expectFocus(page, 'button', /^Open \d+ requests?$/);
    await expect(toolbar.locator('button[tabindex="0"]')).toHaveCount(1);
    for (const pill of ['Open', 'Converted', 'Closed', 'Spam', 'All']) {
      await expect(toolbar.getByRole('button', { name: new RegExp(`^${pill} \\d+ requests?$`) })).toHaveCount(1);
    }
    await page.keyboard.press('ArrowRight');
    await expectFocus(page, 'button', /^Converted \d+ requests?$/);
    await page.keyboard.press('Enter');
    await expect(focused(page)).toHaveAttribute('aria-pressed', 'true');
    await page.keyboard.press('ArrowLeft');
    await page.keyboard.press('Enter');
    await expectFocus(page, 'button', /^Open \d+ requests?$/);
    await expect(focused(page)).toHaveAttribute('aria-pressed', 'true');
  });

  await test.step('Flow 8 step 8.3', async () => {
    const search = page
      .getByRole('searchbox', { name: 'Search requests' })
      .or(page.getByRole('textbox', { name: 'Search requests' }));
    await tabTo(page, search);
    await expect(search).toHaveAttribute('placeholder', 'Name, team or phone');
    await page.keyboard.type(word);
  });

  await test.step('Flow 8 step 8.4', async () => {
    const table = page.getByRole('table', { name: 'Quote requests' });
    await expect(table.getByRole('link', { name: customer })).toBeVisible();
    for (const column of ['Received', 'Name', 'Phone', 'Product', 'Pieces', 'Photos', 'Status']) {
      await expect(table.getByRole('columnheader', { name: column })).toHaveCount(1);
    }
  });

  await test.step('Flow 8 step 8.5', async () => {
    await tabTo(page, page.getByRole('link', { name: customer }));
    await page.keyboard.press('Enter');
    await expect(page).toHaveTitle('Quote Request · CSPS Admin');
    await expect(page.getByRole('heading', { level: 1, name: customer })).toBeVisible();
    await expect(page.getByText(/from the website/).first()).toBeVisible();
    await expect(page.getByRole('main').getByRole('link', { name: 'Quote Requests' })).toBeVisible();
  });

  await test.step('Flow 8 step 8.6', async () => {
    for (const card of ['Request', 'Photos', 'Internal notes', 'History']) {
      await expect(page.getByRole('heading', { name: card, exact: true })).toBeVisible();
    }
    await expect(page.getByRole('list', { name: 'Request photos' })).toBeVisible();
    await expect(page.getByText('Received from the website').first()).toBeVisible();
  });

  await test.step('Flow 8 step 8.7', async () => {
    const box = page.getByRole('textbox', { name: 'Add a note' });
    // The card's hint is linked to the box with aria-describedby (14 D-143), so a screen reader reads it with the field.
    await expect(
      page.getByText("Only staff see these. A note can't be changed or removed after it's added."),
    ).toBeVisible();
    await expect(box).toHaveAccessibleDescription(
      "Only staff see these. A note can't be changed or removed after it's added.",
    );
    await tabTo(page, page.getByRole('button', { name: 'Add Note' }));
    await page.keyboard.press('Enter');
    await expect(box).toHaveAccessibleDescription(/Write a note first\./);
    await tabTo(page, box, { back: true });
    await page.keyboard.type('TEST note');
    await tabTo(page, page.getByRole('button', { name: 'Add Note' }));
    await page.keyboard.press('Enter');
    await expect(page.getByText('Note added.').first()).toBeVisible();
    await expect(page.getByText('TEST note').first()).toBeVisible();
  });

  const menu = page.getByRole('menu');
  await test.step('Flow 8 step 8.8', async () => {
    await tabTo(page, changeStatus, { back: true, max: 120 });
    await expect(changeStatus).toHaveAttribute('aria-haspopup', 'menu');
    await expect(changeStatus).toHaveAttribute('aria-expanded', 'false');
    await page.keyboard.press('Enter');
    await expectFocus(page, 'menuitem', 'Move to Contacted');
    const names = await menu.getByRole('menuitem').allInnerTexts();
    expect(names.map((text) => text.trim())).toEqual([
      'Move to Contacted',
      'Move to Quoted',
      'Move to Closed',
      'Move to Spam',
    ]);
    await page.keyboard.press('ArrowDown');
    await expectFocus(page, 'menuitem', 'Move to Quoted');
    await page.keyboard.press('ArrowUp');
    await expectFocus(page, 'menuitem', 'Move to Contacted');
    await page.keyboard.press('Escape');
    await expect(menu).toHaveCount(0);
    await expect(changeStatus).toBeFocused();
  });

  /** Opens Change Status and picks one item by the arrow keys. */
  async function pick(item: string): Promise<void> {
    await page.keyboard.press('Enter');
    await expect(menu).toBeVisible();
    for (let press = 0; press < 6 && !(await hasFocus(menu.getByRole('menuitem', { name: item }))); press += 1) {
      await page.keyboard.press('ArrowDown');
    }
    await expectFocus(page, 'menuitem', item);
    await page.keyboard.press('Enter');
  }

  await test.step('Flow 8 step 8.9', async () => {
    await pick('Move to Spam');
    const confirm = page.getByRole('dialog', { name: 'Mark this request as spam?' });
    await expect(confirm).toContainText(/Its \d+ photos? will be deleted within a day and can't be brought back\./);
    await expectFocus(page, 'button', 'Cancel');
    await page.keyboard.press('Enter');
    await expect(confirm).toHaveCount(0);
    await expect(changeStatus).toBeFocused();
    await pick('Move to Spam');
    await tabTo(page, confirm.getByRole('button', { name: 'Mark as Spam' }));
    await page.keyboard.press('Enter');
    await expect(page.getByText('This request is now Spam.').first()).toBeVisible();
    await expect(page.getByText('The photos were deleted when this request was marked as spam.')).toBeVisible();
  });

  await test.step('Flow 8 step 8.10', async () => {
    await tabTo(page, changeStatus, { back: true, max: 120 });
    await pick('Move to New');
    await expect(page.getByText('This request is now New.').first()).toBeVisible();
  });

  await test.step('Flow 8 step 8.11', async () => {
    await tabTo(page, page.getByRole('link', { name: 'Turn into Order' }), { max: 120 });
    await page.keyboard.press('Enter');
    await expect(page.getByRole('heading', { level: 1, name: 'New Order' })).toBeVisible();
    await expect(page.getByRole('textbox', { name: /^Customer name/ })).toHaveValue(customer);
    await expect(
      page.getByText(/Filled in from the quote request from .+, received .+\. Add the items and prices, then save\./),
    ).toBeVisible();
    await expect(page.getByRole('link', { name: 'View Request' })).toBeVisible();
  });

  await test.step('Flow 8 step 8.12', async () => {
    await tabTo(page, page.getByLabel(/^Due date/));
    await typeDate(page, manilaDate(5));
    const row = page.getByRole('group', { name: 'Item 1' });
    // The filled-in form already holds one empty item row.
    if ((await row.count()) === 0) {
      await tabTo(page, page.getByRole('button', { name: 'Add Item' }).first());
      await page.keyboard.press('Enter');
    }
    await tabTo(page, row.getByRole('combobox', { name: /^Product type/ }));
    await page.keyboard.type('Basketball Jersey');
    await tabTo(page, row.getByRole('textbox', { name: /^Description/ }));
    await page.keyboard.type('TEST');
    await tabTo(page, row.getByRole('textbox', { name: /^Qty/ }));
    await typeOver(page, '1');
    await tabTo(page, row.getByRole('textbox', { name: /^Unit price/ }));
    await typeOver(page, '100');
    await tabTo(page, page.getByRole('button', { name: 'Save Order' }));
    await page.keyboard.press('Enter');
    await expect(page.getByRole('heading', { level: 1, name: /^ORD-\d{4}-\d{4,}$/ })).toBeVisible();
    await expect(page.getByText('The quote request is now Converted.').first()).toBeVisible();
    await page.goto(`/admin/quote-requests/${id}`);
    await expect(page.getByRole('link', { name: /^Open Order ORD-/ })).toBeVisible();
    await expect(changeStatus).toHaveCount(0);
  });

  await test.step('Flow 8 step 8.13', async () => {
    const remove = page.getByRole('button', { name: 'Delete Request' });
    await tabTo(page, remove, { max: 120 });
    await expect(remove).toBeDisabled();
    await expect(remove).toHaveAccessibleDescription(/A request that became an order can't be deleted\./);
    await expectNoAxeViolations(page);
  });
});
