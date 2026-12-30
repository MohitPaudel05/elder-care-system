import { expect, test } from '@playwright/test'

test('browse fictional visits and recover from a missing route', async ({ page }) => {
  await page.goto('/unknown')
  await page.getByRole('link', { name: 'Back to WeCare' }).click()
  await expect(page.getByText('122/78')).toBeVisible()
  await page.getByRole('button', { name: 'Previous visit' }).click()
  await expect(page.getByText('120/78')).toBeVisible()
  await page.getByRole('button', { name: 'Next visit' }).click()
  await expect(page.getByText('122/78')).toBeVisible()
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
})

test('show offline status and allow a retry', async ({ page }) => {
  await page.route('**/health', route => route.fulfill({ status: 503 }))
  await page.goto('/')
  const check = page.getByRole('button', { name: 'Check API connection' })
  await check.click()
  await expect(page.getByRole('status')).toContainText('API unavailable')
  await page.route('**/health', route => route.fulfill({ body: 'Healthy' }))
  await check.click()
  await expect(page.getByRole('status')).toHaveText('API connected')
})
