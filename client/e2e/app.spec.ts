import { expect, test } from '@playwright/test';
import { createProfile, registerUser, signIn, uniqueEmail } from './helpers';

const fakePlan = {
  id: '11111111-1111-1111-1111-111111111111',
  generatedAt: new Date().toISOString(),
  feedback: null,
  plan: {
    planName: 'E2E Strength Plan',
    days: [
      {
        dayNumber: 1,
        focus: 'Upper Body',
        exercises: [{ name: 'Bench Press', sets: 3, reps: '8-10', restSeconds: 90, notes: null }],
      },
    ],
  },
};

test.describe('auth', () => {
  test('wrong password shows the API error', async ({ page, request }) => {
    const email = uniqueEmail();
    await registerUser(request, email);

    await signIn(page, email, 'WrongPass123!');

    await expect(page.getByText('Invalid credentials.')).toBeVisible();
    await expect(page).toHaveURL(/\/login$/);
  });

  test('guests are redirected from protected pages to login', async ({ page }) => {
    await page.goto('/planner');

    await expect(page).toHaveURL(/\/login$/);
  });

  test('user without a profile is sent to onboarding', async ({ page, request }) => {
    const email = uniqueEmail();
    await registerUser(request, email);

    await signIn(page, email);

    await expect(page).toHaveURL(/\/onboarding\/setup$/);
    await expect(page.getByText('Step 1 of')).toBeVisible();
  });

  test('user with a profile can sign in, sees the dashboard and can log out', async ({ page, request }) => {
    const email = uniqueEmail();
    await createProfile(request, await registerUser(request, email));

    await signIn(page, email);

    await expect(page).toHaveURL(/\/dashboard$/);
    await expect(page.getByRole('heading', { name: 'Dashboard' })).toBeVisible();

    await page.getByRole('button', { name: 'Log out' }).click();
    await expect(page).toHaveURL(/\/login$/);

    await page.goto('/dashboard');
    await expect(page).toHaveURL(/\/login$/);
  });
});

test.describe('planner', () => {
  test('generates a plan from the wizard and shows it in the canvas', async ({ page, request }) => {
    const email = uniqueEmail();
    await createProfile(request, await registerUser(request, email));

    let generateBody: { message?: string } | undefined;
    await page.route('**/api/workout/generate', async (route) => {
      generateBody = route.request().postDataJSON();
      await route.fulfill({ json: fakePlan });
    });

    await signIn(page, email);
    await page.getByRole('link', { name: /planner/i }).first().click();
    await page.getByPlaceholder('e.g., avoid legs today, only 45 min').fill('only 45 min');
    await page.getByRole('button', { name: 'Generate My Plan' }).click();

    await expect(page.getByRole('heading', { name: 'E2E Strength Plan' })).toBeVisible();
    await expect(page.getByText('1 training days')).toBeVisible();
    expect(generateBody?.message).toContain('only 45 min');
  });

  test('shows a toast with the API error when generation fails', async ({ page, request }) => {
    const email = uniqueEmail();
    await createProfile(request, await registerUser(request, email));

    await page.route('**/api/workout/generate', (route) =>
      route.fulfill({ status: 503, json: { error: 'AI service is unavailable. Try again later.' } }),
    );

    await signIn(page, email);
    await page.getByRole('link', { name: /planner/i }).first().click();
    await page.getByRole('button', { name: 'Generate My Plan' }).click();

    await expect(page.getByText('AI service is unavailable. Try again later.')).toBeVisible();
    await expect(page.getByRole('button', { name: 'Generate My Plan' })).toBeVisible();
  });
});

test.describe('history', () => {
  test('shows the empty state for a new user', async ({ page, request }) => {
    const email = uniqueEmail();
    await createProfile(request, await registerUser(request, email));

    await signIn(page, email);
    await expect(page).toHaveURL(/\/dashboard$/);
    await page.goto('/history');

    await expect(page.getByText('No workouts generated yet.')).toBeVisible();
  });
});
