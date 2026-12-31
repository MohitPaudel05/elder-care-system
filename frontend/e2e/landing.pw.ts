import { expect, test } from '@playwright/test'

test('home page loads the local photo and provides an accessible guide', async ({ page }) => {
  await page.goto('/')
  const photo = page.getByRole('img', { name: /nurse checking/i })
  await expect(photo).toHaveJSProperty('naturalWidth', 1536)
  await expect(page.getByRole('heading', { level: 1 })).toContainText('Stay close')
  await page.getByRole('main').getByRole('button', { name: 'How it works' }).click()
  await expect(page.getByRole('dialog')).toHaveAccessibleName('How it works')
  await page.keyboard.press('Escape')
  await expect(page.getByRole('dialog')).toHaveCount(0)
  for (const name of ['For families', 'For nurses']) {
    const menu = page.getByRole('button', { name: 'Open menu' })
    if (await menu.isVisible()) {
      await menu.click()
      await expect(page.getByRole('navigation').getByText('How it works')).toBeFocused()
    }
    await page.getByRole('button', { name }).click()
    await expect(page.getByRole('dialog')).toHaveAccessibleName(name)
    await page.getByRole('button', { name: 'Close', exact: true }).click()
  }
})

test('missing routes return home and the guide links to sample visits', async ({ page }) => {
  await page.goto('/unknown')
  await page.getByRole('link', { name: 'Back to WeCare' }).click()
  await page.getByRole('main').getByRole('button', { name: 'How it works' }).click()
  await page.getByRole('link', { name: 'View sample readings' }).click()
  await expect(page).toHaveURL(/\/preview$/)
  await page.getByRole('link', { name: 'WeCare' }).click()
  await expect(page.getByRole('link', { name: 'Sign in' })).toHaveAttribute('href', '/login')
  await expect(page.getByRole('link', { name: 'Create family account' })).toHaveAttribute('href', '/register')
})

test('layout fits narrow phones, tablets and desktops', async ({ page }) => {
  await page.goto('/')
  await page.evaluate(() => document.fonts.ready.then(() => true))
  for (const width of [320, 375, 520, 768, 851, 1024, 1280, 1536]) {
    await page.setViewportSize({ width, height: 900 })
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width)
  }
})
