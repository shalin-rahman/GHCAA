import { test, expect, Page } from '@playwright/test';
import { AuthHelper } from './utils/auth-helper';

// The directory opens in table view.
async function openCardView(page: Page) {
  await page.locator('.view-toggle').getByRole('button', { name: 'Card' }).click();
  await expect(page.locator('.member-card').first()).toBeVisible();
}

test.describe('Alumni Directory E2E', () => {
  let auth: AuthHelper;

  test.beforeEach(async ({ page }) => {
    auth = new AuthHelper(page);
    await auth.login('2512006', '2512006');
  });

  test.afterEach(async ({ page }) => {
    await auth.logout();
  });

  test('Member can view the alumni directory with member cards', async ({ page }) => {
    await page.goto('/portal/directory');
    await expect(page).toHaveURL(/.*portal\/directory/);

    // Verify header
    await expect(page.getByRole('heading', { name: 'Alumni Directory' })).toBeVisible();
    await expect(page.getByText('Find and connect with fellow Haragangians')).toBeVisible();

    // Verify filter section exists
    await expect(page.locator('.filters')).toBeVisible();
    await expect(page.locator('input[placeholder*="Search by name"]')).toBeVisible();

    await openCardView(page);
    const firstCard = page.locator('.member-card').first();
    await expect(firstCard.locator('h4')).toBeVisible();
    await expect(firstCard.locator('.academic-batch')).toBeVisible();
  });

  test('Member can search by name in the directory', async ({ page }) => {
    await page.goto('/portal/directory');
    await page.waitForLoadState('networkidle');

    const searchInput = page.locator('input[placeholder*="Search by name"]');
    await searchInput.fill('Test');
    await page.waitForTimeout(1000); // Debounce wait

    // After searching, result count may change
    const resultsSummary = page.locator('.results-summary');
    const hasSummary = await resultsSummary.isVisible({ timeout: 5000 }).catch(() => false);
    if (hasSummary) {
      await expect(resultsSummary).toContainText('Showing');
    }
  });

  test('Member can filter directory by blood group', async ({ page }) => {
    await page.goto('/portal/directory');
    await page.waitForLoadState('networkidle');

    // Select a blood group
    const filtered = page.waitForResponse(r => r.url().includes('APositive'));
    await page.locator('#dir-blood').selectOption('APositive');
    expect((await filtered).ok()).toBeTruthy();

    // Either filtered rows or the empty state
    await expect(
      page.locator('.data-table').getByRole('button', { name: 'Profile Details' }).first()
        .or(page.locator('.data-table .empty-state'))
    ).toBeVisible();
  });

  test('Member can view another member profile from directory', async ({ page }) => {
    await page.goto('/portal/directory');
    await page.waitForLoadState('networkidle');

    await openCardView(page);
    await page.locator('.member-card').first().getByRole('button', { name: 'Profile Details' }).click();

    const modal = page.locator('.modal-overlay');
    await expect(modal).toBeVisible();
    await expect(modal.getByText('Member Profile')).toBeVisible();
    await expect(modal.getByText('Personal Information')).toBeVisible();
    await expect(modal.getByText('Academic Summary')).toBeVisible();
    await expect(modal.getByText('Contact Information')).toBeVisible();

    await modal.locator('.close-btn').click();
    await expect(modal).not.toBeVisible();
  });
});
