import { expect, test, type Page } from '@playwright/test'

async function start(page: Page, conflict = false) {
  let saved = false
  const posts: object[] = []
  const names = ['Hari Shrestha', 'Laxmi Gurung', 'Maya Rai']
  await page.clock.setFixedTime(new Date('2026-12-30T05:45:00Z'))
  await page.route('**/api/v1/**', route => {
    const req = route.request()
    const url = new URL(req.url())
    const path = url.pathname.slice('/api/v1'.length)
    const send = (json: unknown) => route.fulfill({ json })
    if (path === '/auth/login') return send({ accessToken: 'test', expiresAt: '2026-12-30T06:45:00Z' })
    expect(req.headers().authorization).toBe('Bearer test')
    if (path === '/auth/me') return send({ role: 'Nurse', emailConfirmed: true, email: 'nurse@example.test', fullName: 'Sita Thapa' })
    if (path === '/notifications/unread-count') return send({ count: 1 })
    if (path === '/notifications') return send({ items: [], totalCount: 0 })
    if (path === '/nurse/my-assignments') return send([{ id: 'a', elderlyId: '0', elderlyName: names[0], recurringDays: ['Wednesday'] }])
    if (path.startsWith('/nurse/parents/')) {
      const first = path.endsWith('/0')
      return send({ dateOfBirth: first ? '1948-01-01' : '1955-01-01', address: first ? 'Baluwatar, Kathmandu' : 'Lazimpat, Kathmandu',
        recurringDays: ['Wednesday'], allergies: 'Sample allergy',
        emergencyContacts: [{ id: 'c', name: 'Family contact', relationship: 'Son', phoneNumber: '+9779800000001' }] })
    }
    const day = url.searchParams.get('fromDate')
    function visit(i: number) {
      const done = i === 2 || (i === 0 && saved)
      return { id: String(i), elderlyId: String(i), elderlyName: names[i], scheduledDate: day ?? '2026-12-30',
        nurseName: 'Sita Thapa', status: done ? 'Completed' : 'Scheduled', visitedAt: done ? '2026-12-30T04:45:00Z' : null }
    }
    if (path === '/nurse/visits') {
      expect(day).toBe(url.searchParams.get('toDate'))
      return send(day === '2026-12-30' ? [visit(0), visit(1), visit(2)] : day === '2026-12-31' ? [visit(1)] : [])
    }
    if (path === '/visits/0/complete') {
      expect(req.method()).toBe('POST')
      posts.push(req.postDataJSON())
      saved = true
      if (conflict) return route.fulfill({ status: 409 })
      return send({ ...visit(0), ...req.postDataJSON() })
    }
    throw Error('Unexpected request: ' + path)
  })
  await page.goto('/login')
  await page.getByLabel('Email address').fill('nurse@example.test')
  await page.getByLabel('Password', { exact: true }).fill('fictional')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByText('1 of 3 visits completed')).toBeVisible()
  await expect(page.getByText('Baluwatar, Kathmandu')).toBeVisible()
  await expect(page.getByText('Lazimpat, Kathmandu')).toBeVisible()
  return posts
}

test('daily visits, details and flagged recording', async ({ page }, info) => {
  const posts = await start(page)
  await page.evaluate(() => document.fonts.ready.then(() => true))
  await page.screenshot({ path: info.outputPath('nurse.png'), fullPage: true, animations: 'disabled' })
  await page.getByText('View details').first().click()
  await expect(page.getByText('Sample allergy')).toBeVisible()
  await expect(page.getByRole('link', { name: '+9779800000001' })).toHaveAttribute('href', 'tel:+9779800000001')
  await page.keyboard.press('Escape')
  await page.getByText('Record visit').first().click()
  await expect(page.getByRole('dialog')).toHaveAccessibleName(/Record visit · Hari/)
  await page.getByLabel('Visit time').fill('13:30')
  await page.getByLabel('Oxygen').fill('101')
  await page.getByText('Complete visit').click()
  expect(await page.getByLabel('Oxygen').evaluate(el => (el as HTMLInputElement).validity.rangeOverflow)).toBe(true)
  await page.getByLabel('Oxygen').fill('97')
  await page.getByText('Complete visit').click()
  await expect(page.getByRole('alert')).toContainText('future')
  await page.getByLabel('Visit time').clear()
  await page.getByLabel('Oxygen').clear()
  await page.getByText('Complete visit').click()
  await expect(page.getByRole('alert')).toContainText('Enter a reading')
  await page.getByLabel('Systolic').fill('122')
  await page.getByLabel('Diastolic').fill('78')
  await page.getByLabel('Oxygen').fill('97')
  await page.getByLabel('Visit time').fill('10:20')
  await page.getByLabel('Flag for attention').check()
  await page.getByText('Complete visit').click()
  expect(posts).toHaveLength(0)
  await page.getByLabel('Reason for flagging').fill('Example follow-up')
  await page.getByText('Complete visit').click()
  await expect(page.getByText('2 of 3 visits completed')).toBeVisible()
  expect(posts).toMatchObject([{ vitals: { systolicBp: 122, diastolicBp: 78, spO2: 97 },
    visitedAt: '2026-12-30T10:20:00+05:45', requiresAttention: true, attentionDetails: 'Example follow-up' }])
  await expect(page.getByText('Record visit')).toHaveCount(1)
  await page.getByRole('button', { name: /Hari Shrestha/ }).click()
  await expect(page.getByText('Example follow-up')).toBeVisible()
})

test('schedule crosses a year boundary, future dates are read only, and parents are accessible', async ({ page }) => {
  await start(page)
  await page.getByRole('button', { name: /Thursday, 31 December/ }).click()
  await expect(page.getByText('0 of 1 visit completed')).toBeVisible()
  await expect(page.getByText('Record visit')).toHaveCount(0)
  await page.getByLabel('Next week').click()
  await expect(page.getByText('Thursday, 7 January 2027')).toBeVisible()
  await expect(page.getByText('No visits scheduled for this day.')).toBeVisible()
  await page.getByRole('button', { name: 'Parents' }).click()
  await page.getByText('Hari Shrestha').click()
  await expect(page.getByText('Sample allergy')).toBeVisible()
  await page.getByLabel('Close').click()
  await page.getByLabel('Notifications').click()
  await expect(page.getByText('No notifications yet.')).toBeVisible()
})

test('notes only and conflicting completion do not lead to a duplicate save', async ({ page }) => {
  const posts = await start(page, true)
  await page.getByText('Record visit').first().click()
  await page.getByLabel('Observations and notes').fill('Example note')
  await page.getByText('Complete visit').click()
  await expect(page.getByRole('alert')).toContainText('no longer scheduled')
  await expect(page.getByText('Complete visit')).toBeDisabled()
  expect(posts).toMatchObject([{ observations: 'Example note', vitals: null, requiresAttention: false }])
  await page.getByLabel('Close').click()
  await expect(page.getByText('2 of 3 visits completed')).toBeVisible()
})
