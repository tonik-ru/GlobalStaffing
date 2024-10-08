import { expect, test } from '@playwright/test';

test('test browser', async ({ page }) => {
	// point this to wherever you want
	await page.goto('localhost:5555');
  
	// keep browser open
	await page.pause()
  })

// test('index page has expected h1', async ({ page }) => {
// 	await page.goto('/');
// 	// await expect(page.getByRole('heading', { name: 'Welcome to SvelteKit' })).toBeVisible();
// });
