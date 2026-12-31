import { expect, test, type Page } from '@playwright/test'

const email = 'family@example.test'
const password = 'Test-Only42!'
const ticket = { accessToken: 'test-session', expiresAt: new Date(Date.now() + 3600000).toISOString() }

async function mockAccount(page: Page, role: string, emailConfirmed = true) {
  if (role === 'Nurse') {
    await page.route('**/api/v1/nurse/visits?*', route => route.fulfill({ json: [] }))
    await page.route('**/api/v1/notifications/unread-count', route => route.fulfill({ json: { count: 0 } }))
  }
  if (role === 'Family') {
    await page.route('**/api/v1/elderly?*', route => route.fulfill({ json: { items: [], totalCount: 0 } }))
    await page.route('**/api/v1/notifications/unread-count', route => route.fulfill({ json: { count: 0 } }))
  }
  await page.route('**/api/v1/auth/me', route => {
    expect(route.request().headers().authorization).toBe('Bearer test-session')
    return route.fulfill({ json: { email, role, emailConfirmed, fullName: 'Test User' } })
  })
  await page.route('**/api/v1/auth/login', route => {
    expect(route.request().postDataJSON()).toEqual({ email, password })
    return route.fulfill({ json: ticket })
  })
}

async function login(page: Page) {
  await page.getByLabel('Email address').fill(email)
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
}

for (const role of ['Admin', 'Nurse', 'Family']) {
  test(role + ' lands on its own protected route and signs out', async ({ page }) => {
    await mockAccount(page, role)
    await page.route('**/api/v1/auth/logout', route => {
      expect(route.request().headers().authorization).toBe('Bearer test-session')
      return route.fulfill({ status: 204 })
    })
    await page.goto('/admin')
    await expect(page).toHaveURL(/\/login$/)
    await login(page)
    const heading = { Family: 'Add your first parent', Nurse: 'Today’s visits', Admin: 'Admin account' }[role]
    await expect(page.getByRole('heading', { name: heading })).toBeVisible()
    await page.evaluate(() => {
      history.pushState({}, '', location.pathname === '/admin' ? '/nurse' : '/admin')
      dispatchEvent(new PopStateEvent('popstate'))
    })
    await expect(page).toHaveURL(new RegExp('/' + role.toLowerCase() + '$'))
    if (role === 'Nurse') await page.getByRole('link', { name: 'Profile' }).click()
    if (role === 'Family') {
      const menu = page.getByRole('button', { name: 'Toggle family navigation' })
      if (await menu.isVisible()) await menu.click()
      await page.getByRole('link', { name: 'Settings' }).click()
    }
    await page.getByRole('button', { name: /Sign out/ }).click()
    await expect(page).toHaveURL(/\/login$/)
    await page.goBack()
    await expect(page.getByText(email)).toHaveCount(0)
  })
}

test('expired sessions return to sign in', async ({ page }) => {
  await page.clock.install()
  await mockAccount(page, 'Family')
  await page.goto('/login')
  await login(page)
  await expect(page).toHaveURL(/\/family$/)
  await page.clock.fastForward('01:01:00')
  await expect(page).toHaveURL(/\/login$/)
})

test('revoked token clears the session on resend', async ({ page }) => {
  await mockAccount(page, 'Family', false)
  await page.route('**/api/v1/auth/resend-verification-email', route => route.fulfill({ status: 401 }))
  await page.goto('/login')
  await login(page)
  await page.getByRole('link', { name: 'Verify email' }).click()
  await page.getByRole('button', { name: 'Resend token' }).click()
  await expect(page).toHaveURL(/\/login$/)
})

test('registration omits role and supports verification and resend', async ({ page }) => {
  await mockAccount(page, 'Family', false)
  await page.route('**/api/v1/auth/register', route => {
    expect(route.request().postDataJSON()).toEqual({ email, password, fullName: 'Test User', phoneNumber: null })
    return route.fulfill({ status: 201, json: ticket })
  })
  await page.route('**/api/v1/auth/resend-verification-email', route => {
    expect(route.request().headers().authorization).toBe('Bearer test-session')
    return route.fulfill({ status: 202 })
  })
  await page.route('**/api/v1/auth/verify-email', route => {
    expect(route.request().headers().authorization).toBe('Bearer test-session')
    return route.fulfill({ status: route.request().postDataJSON().token === 'valid+/=' ? 204 : 400 })
  })
  await page.goto('/')
  await page.getByRole('link', { name: 'Create family account' }).click()
  await page.getByLabel('Full name').fill('Test User')
  await page.getByLabel('Email address').fill(email)
  await page.getByLabel('New password', { exact: true }).fill(password)
  await page.getByLabel('Confirm password').fill('mismatch')
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page.getByRole('alert')).toContainText('match')
  await page.getByLabel('Confirm password').fill(password)
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page).toHaveURL(/\/verify-email$/)
  await page.getByLabel('Verification token').fill('expired')
  await page.getByRole('button', { name: 'Verify email' }).click()
  await expect(page.getByRole('alert')).toContainText('expired')
  await page.getByRole('button', { name: 'Resend token' }).click()
  await expect(page.getByRole('status')).toContainText('requested')
  await page.getByLabel('Verification token').fill('valid+/=')
  await page.getByRole('button', { name: 'Verify email' }).click()
  await expect(page.getByText('Add your first parent')).toBeVisible()
  await expect(page.getByRole('link', { name: 'Verify email' })).toHaveCount(0)
  await expect(page).toHaveURL(/\/family$/)
  await page.reload()
  await expect(page).toHaveURL(/\/login$/)
})

test('password recovery uses the emailed token and requires a fresh login', async ({ page }) => {
  await page.route('**/api/v1/auth/forgot-password', route => {
    expect(route.request().postDataJSON()).toEqual({ email })
    return route.fulfill({ status: 202 })
  })
  await page.route('**/api/v1/auth/reset-password', route => {
    expect(route.request().postDataJSON()).toEqual({ email, token: 'example+/=', newPassword: password })
    return route.fulfill({ status: 204 })
  })
  await page.goto('/login')
  await page.getByText('Forgot password?').click()
  await page.getByLabel('Email address').fill(email)
  await page.getByRole('button', { name: 'Send reset token' }).click()
  await page.getByText('Enter reset token').click()
  await expect(page.getByLabel('Email address')).toHaveValue(email)
  await page.getByLabel('Reset token').fill('example+/=')
  await page.getByLabel('New password', { exact: true }).fill(password)
  await page.getByLabel('Confirm password').fill(password)
  await page.getByRole('button', { name: 'Reset password' }).click()
  await expect(page.getByText('Password updated')).toBeVisible()
  await page.getByText('Back to sign in').click()
  await expect(page).toHaveURL(/\/login$/)
})

test('login handles failure and throttling without displaying raw API messages', async ({ page }) => {
  let status = 401
  await page.route('**/api/v1/auth/login', route => route.fulfill({ status, json: { detail: 'internal error' } }))
  await page.goto('/login')
  await login(page)
  await expect(page.getByRole('alert')).toContainText('Check your email')
  status = 429
  await login(page)
  await expect(page.getByRole('alert')).toContainText('Too many requests')
  await expect(page.getByRole('alert')).not.toContainText('internal error')
})
