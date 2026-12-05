import { render, screen, waitFor } from '@testing-library/react';
import App from '../App';

beforeEach(() => {
  global.fetch = jest.fn(() =>
    Promise.resolve({ ok: true, json: () => Promise.resolve([]) })
  );
});

afterEach(() => {
  delete global.fetch;
});

test('renders the home page with the connection search form', async () => {
  render(<App />);

  expect(screen.getByPlaceholderText('Skąd jedziemy?')).toBeInTheDocument();
  expect(screen.getByPlaceholderText('Dokąd jedziemy?')).toBeInTheDocument();
  expect(screen.getByRole('button', { name: 'Szukaj' })).toBeInTheDocument();
  // waitFor also lets the map report fetch settle before the test ends
  await waitFor(() =>
    expect(global.fetch).toHaveBeenCalledWith(expect.stringContaining('/api/report'))
  );
});
