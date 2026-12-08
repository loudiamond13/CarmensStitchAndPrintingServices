import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { expectNoAxeViolations } from '@/test/axe';
import { PUBLIC_COPY } from '../copy';
import { ProductsError } from './ProductsError';

const { errors } = PUBLIC_COPY.states;

describe('ProductsError (UI-SPEC P1 and H1 States)', () => {
  it('says the product lines failed, with the reassurance line and Try Again, by default', () => {
    render(<ProductsError onRetry={vi.fn()} />);
    const alert = screen.getByRole('alert');
    expect(alert).toHaveTextContent(errors.products);
    expect(alert).toHaveTextContent(errors.body);
    expect(screen.getByRole('button', { name: errors.retry })).toBeInTheDocument();
  });

  it('shows the given title over the reassurance line', () => {
    render(<ProductsError onRetry={vi.fn()} title="Couldn't load our contact details." />);
    const alert = screen.getByRole('alert');
    expect(alert).toHaveTextContent("Couldn't load our contact details.");
    expect(alert).toHaveTextContent(errors.body);
  });

  it('calls onRetry on Try Again', async () => {
    const onRetry = vi.fn();
    render(<ProductsError onRetry={onRetry} />);
    await userEvent.click(screen.getByRole('button', { name: errors.retry }));
    expect(onRetry).toHaveBeenCalledOnce();
  });

  it('has no axe violations', async () => {
    const { container } = render(<ProductsError onRetry={vi.fn()} />);
    await expectNoAxeViolations(container);
  });
});
