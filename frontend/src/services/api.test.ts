import { describe, expect, it, vi, afterEach } from 'vitest'
import { api, ApiError, problemMessage, queryString } from './api'

describe('problemMessage', () => {
  it('prefers validation errors', () => {
    expect(problemMessage({ errors: { Email: ['Email is required.'] }, detail: 'x' }, 'fallback'))
      .toBe('Email is required.')
  })
  it('falls back to detail then title then fallback', () => {
    expect(problemMessage({ detail: 'Nope' }, 'fallback')).toBe('Nope')
    expect(problemMessage({ title: 'Bad request' }, 'fallback')).toBe('Bad request')
    expect(problemMessage(null, 'fallback')).toBe('fallback')
    expect(problemMessage('oops', 'fallback')).toBe('fallback')
  })
})

describe('queryString', () => {
  it('skips empty values', () => {
    expect(queryString({ page: 2, search: '', priority: undefined, status: 'New' }))
      .toBe('?page=2&status=New')
    expect(queryString({})).toBe('')
  })
})

describe('api client', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('sends credentials and parses JSON', async () => {
    const fetchMock = vi.fn(async (_url: string, _init?: RequestInit) =>
      new Response(JSON.stringify({ ok: true }), { status: 200 }),
    )
    vi.stubGlobal('fetch', fetchMock)
    await expect(api.get('/api/v1/users/me')).resolves.toEqual({ ok: true })
    expect(fetchMock.mock.calls[0][1]?.credentials).toBe('include')
  })

  it('throws ApiError with ProblemDetails message on 401', async () => {
    vi.stubGlobal('fetch', vi.fn(async () =>
      new Response(JSON.stringify({ title: 'Unauthorized', detail: 'Session expired.' }), { status: 401 }),
    ))
    await expect(api.get('/api/v1/users/me')).rejects.toMatchObject({
      status: 401, message: 'Session expired.',
    } satisfies Partial<ApiError>)
  })

  it('reports unreachable API clearly', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => { throw new TypeError('network') }))
    await expect(api.get('/health/ready')).rejects.toMatchObject({ status: 0 })
  })
})
