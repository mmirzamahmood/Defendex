import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { Pagination, SeverityBadge } from './ui'
import { normalizeKeyCounts } from '../hooks/report'

describe('SeverityBadge', () => {
  it('shows severity as text, not colour alone', () => {
    render(<SeverityBadge value="Critical" />)
    expect(screen.getByText('Critical')).toBeInTheDocument()
  })
})

describe('Pagination', () => {
  it('disables previous on first page and reports totals', () => {
    render(<Pagination page={1} pageSize={20} totalCount={45} onPage={() => {}} />)
    expect(screen.getByRole('button', { name: 'Previous' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Next' })).toBeEnabled()
    expect(screen.getByText(/Page 1 of 3/)).toBeInTheDocument()
  })
})

describe('normalizeKeyCounts', () => {
  it('accepts key/count and priority/count variants', () => {
    expect(normalizeKeyCounts([{ key: 'New', count: 3 }])).toEqual([{ key: 'New', count: 3 }])
    expect(normalizeKeyCounts([{ priority: 'High', count: 2 }])).toEqual([{ key: 'High', count: 2 }])
    expect(normalizeKeyCounts(undefined)).toEqual([])
  })
})
