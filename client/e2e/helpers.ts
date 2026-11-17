import { expect, type APIRequestContext, type Page } from '@playwright/test';

const API = process.env.E2E_API_URL ?? 'http://localhost:5000';
export const PASSWORD = 'Passw0rd!x';

export function uniqueEmail(): string {
  return `e2e-${Date.now()}-${Math.floor(Math.random() * 1e6)}@example.com`;
}

export async function registerUser(request: APIRequestContext, email: string): Promise<string> {
  const res = await request.post(`${API}/api/auth/register`, { data: { email, password: PASSWORD } });
  expect(res.ok()).toBeTruthy();
  return (await res.json()).token as string;
}

export async function createProfile(request: APIRequestContext, token: string): Promise<void> {
  const res = await request.put(`${API}/api/profile`, {
    headers: { Authorization: `Bearer ${token}` },
    data: {
      firstName: 'Test',
      lastName: 'User',
      heightCm: 180,
      weightKg: 80,
      age: 28,
      gender: 'Male',
      level: 'Beginner',
      goal: 'MuscleGain',
      availableEquipment: 1,
      workoutsPerWeek: 3,
      healthIssues: '',
      notes: '',
    },
  });
  expect(res.ok()).toBeTruthy();
}

export async function signIn(page: Page, email: string, password = PASSWORD): Promise<void> {
  await page.goto('/login');
  await page.getByLabel('Email').fill(email);
  await page.getByLabel('Password').fill(password);
  await page.getByRole('button', { name: 'Sign in' }).click();
}
