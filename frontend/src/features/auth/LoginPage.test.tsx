import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AuthProvider } from '../../app/auth'
import LoginPage from './LoginPage'

function renderLogin() {
  return render(
    <MemoryRouter>
      <AuthProvider>
        <LoginPage />
      </AuthProvider>
    </MemoryRouter>,
  )
}

describe('LoginPage', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('renders sign-in form and demo accounts; click fills credentials', async () => {
    vi.stubGlobal('fetch', vi.fn(async () =>
      new Response(JSON.stringify({ title: 'Unauthorized' }), { status: 401 }),
    ))
    const user = userEvent.setup()
    renderLogin()

    expect(await screen.findByRole('heading', { name: 'DEFENDEX' })).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toBeInTheDocument()
    expect(screen.getByLabelText('Password')).toBeInTheDocument()

    await user.click(screen.getByRole('button', { name: /Security Analyst/ }))
    expect(screen.getByLabelText('Email')).toHaveValue('analyst@defendex.local')
    expect(screen.getByLabelText('Password')).toHaveValue('Analyst!234')
  })

  it('shows ProblemDetails error on failed sign-in', async () => {
    vi.stubGlobal('fetch', vi.fn(async (url: string) =>
      url.includes('/auth/login')
        ? new Response(JSON.stringify({ detail: 'Invalid email or password.' }), { status: 401 })
        : new Response(JSON.stringify({ title: 'Unauthorized' }), { status: 401 }),
    ))
    const user = userEvent.setup()
    renderLogin()

    await user.click(await screen.findByRole('button', { name: /Administrator/ }))
    await user.click(screen.getByRole('button', { name: 'Sign in' }))
    await waitFor(() =>
      expect(screen.getByRole('alert')).toHaveTextContent('Invalid email or password.'),
    )
  })
})
