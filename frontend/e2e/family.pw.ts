import { expect, test, type Page } from '@playwright/test'

const parent = { id: 'p1', fullName: 'Maya Rai', relation: 'Mother', dateOfBirth: '1952-02-01', isPrimary: true,
  address: 'Sample home', gender: 'Female' }
const other = { ...parent, id: 'p2', fullName: 'Hari Rai', relation: 'Father', isPrimary: false }
const readings = [122, 125, 123, 121, 124, 122].map((value, i) => ({
  recordedAt: new Date(Date.UTC(2026, 11, 20 - i * 7, 4, 45)).toISOString(),
  systolicBp: value, diastolicBp: [78, 81, 79, 80, 82, 79][i], bloodSugar: 108, heartRate: 72, spO2: 97,
}))
const visits = readings.map((r, i) => ({ id: 'visit' + i, scheduledDate: r.recordedAt.slice(0, 10),
  nurseName: i === 2 ? 'Rekha Shrestha' : 'Sita Thapa', elderlyName: parent.fullName, status: 'Completed',
  observations: 'Sample notes', vitals: r, visitedAt: r.recordedAt }))

async function start(page: Page, empty = false) {
  let unread = 1
  const parents = empty ? [] : [parent, other]
  await page.clock.setFixedTime(new Date('2026-12-30T04:00:00Z'))
  await page.route('**/api/v1/**', route => {
    const req = route.request()
    const url = new URL(req.url())
    const path = url.pathname.slice('/api/v1'.length)
    const send = (json: unknown) => route.fulfill({ json })
    if (path === '/auth/login') return send({ accessToken: 'test', expiresAt: '2026-12-30T05:00:00Z' })
    expect(req.headers().authorization).toBe('Bearer test')
    if (path === '/auth/me') return send({ fullName: 'Asha Rai', role: 'Family', emailConfirmed: true, email: 'asha@example.test' })
    if (path === '/notifications/unread-count') return send({ count: unread })
    if (path === '/notifications/a/read') {
      unread = 0
      return route.fulfill({ status: 204 })
    }
    if (path === '/notifications') return send({ totalCount: 1, items: [{ id: 'a', visitId: 'visit0', eventType: 'Flagged',
      createdAt: readings[0].recordedAt, readAt: unread ? null : readings[0].recordedAt }] })
    if (path === '/visits/visit0') return send(visits[0])
    if (path === '/elderly' && req.method() === 'POST') {
      expect(req.postDataJSON()).toMatchObject({ fullName: parent.fullName, relation: 'Mother', bloodGroup: null })
      parents.push(parent)
      return route.fulfill({ status: 201, json: parent })
    }
    if (path === '/elderly') return send({ items: parents, totalCount: parents.length })
    if (path === '/elderly/p1/vitals/history') return send(readings)
    if (path === '/elderly/p2/vitals/history') return send([{ recordedAt: readings[0].recordedAt, heartRate: 67 }])
    if (path === '/elderly/p2/visits') return send([])
    if (path === '/elderly/p1/family') return send([{ userId: '1', name: 'Asha Rai', relation: 'Daughter', isPrimary: true }])
    if (path === '/elderly/p1/visits') {
      if (url.searchParams.get('status') === 'Scheduled') return send(['2027-01-08', '2027-01-01', '2026-12-01'].map(date =>
        ({ id: date, scheduledDate: date, status: 'Scheduled', nurseName: 'Sita Thapa', elderlyName: parent.fullName })))
      if (url.searchParams.get('status') === 'Missed') return send([])
      return send(visits)
    }
    throw new Error('Unexpected request: ' + path)
  })
  await page.goto('/login')
  await page.getByLabel('Email address').fill('asha@example.test')
  await page.getByLabel('Password', { exact: true }).fill('fictional')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).toHaveURL(/\/family$/)
  await expect(page.getByRole('heading', { name: 'Good morning, Asha' })).toBeVisible()
}

async function nav(page: Page, name: string) {
  const menu = page.getByRole('button', { name: 'Toggle family navigation' })
  if (await menu.isVisible()) await menu.click()
  await page.getByRole('navigation').getByRole('button', { name, exact: true }).click()
}

test('overview shows the nearest visit and switches profiles without mixing readings', async ({ page }, info) => {
  await start(page)
  await expect(page.getByText('122/78', { exact: true }).first()).toBeVisible()
  await expect(page.getByText(/Friday,? 1 January/)).toBeVisible()
  await expect(page.getByText('View details')).toHaveCount(3)
  await page.evaluate(() => document.fonts.ready.then(() => true))
  await page.screenshot({ path: info.outputPath('overview.png'), fullPage: true })
  await page.getByLabel('Blood pressure history').selectOption('12')
  for (const width of [320, 375, 768, 1051, 1280, 1536]) {
    await page.setViewportSize({ width, height: 900 })
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(width)
    expect(await page.locator('.fd-gridline span').evaluateAll(labels =>
      labels.every(el => el.clientHeight <= parseFloat(getComputedStyle(el).lineHeight) + 1))).toBe(true)
  }
  await page.getByText('View details').first().click()
  await expect(page.getByText('Sample notes').first()).toBeVisible()
  await page.getByText('View schedule').click()
  await expect(page.getByText('8 January 2027').first()).toBeVisible()
  await nav(page, 'Overview')
  await page.getByLabel('Selected parent').selectOption('p2')
  await expect(page.getByText('67', { exact: true })).toBeVisible()
  await expect(page.getByText('122/78', { exact: true })).toHaveCount(0)
  await expect(page.getByText('No upcoming visits scheduled.')).toBeVisible()
  await nav(page, 'Family access')
  await expect(page.getByText(/Only the primary/)).toBeVisible()
})

test('first parent registration and profile', async ({ page }) => {
  await start(page, true)
  await page.getByRole('button', { name: 'Add parent' }).click()
  await page.getByLabel('Full name').fill(parent.fullName)
  await page.getByLabel('Relationship').fill(parent.relation)
  await page.getByLabel('Gender').selectOption('Female')
  await page.getByLabel('Date of birth').fill(parent.dateOfBirth)
  await page.getByLabel('Home address').fill(parent.address)
  await page.getByText('Save parent').click()
  await page.getByText('View profile').click()
  await expect(page.getByText(parent.address)).toBeVisible()
})

test('family navigation and notification read state', async ({ page }) => {
  await start(page)
  await nav(page, 'Family access')
  await expect(page.getByText(/Daughter/)).toBeVisible()
  await nav(page, 'Health records')
  await expect(page.getByText('108 mg/dL').first()).toBeVisible()
  await nav(page, 'Visit history')
  await expect(page.getByText('View details')).toHaveCount(6)
  const bell = page.getByRole('button', { name: 'Open notifications' })
  await expect(bell).toHaveText('1')
  await bell.click()
  await page.getByText(/Flagged visit/).click()
  await expect(page.getByText('Sample notes')).toBeVisible()
  await page.getByText('Mark as read').click()
  await expect(bell).toHaveText('')
})
