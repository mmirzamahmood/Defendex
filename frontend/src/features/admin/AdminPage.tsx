import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api, ApiError } from '../../services/api'
import type { AdminUser, Integration, Role } from '../../types'
import { ALL_ROLES } from '../../types'
import {
  Card, EmptyState, ErrorState, Loading, PageHeader, StatusBadge,
  btnGhostCls, labelCls,
} from '../../components/ui'
import { formatDateTime, timeAgo } from '../../hooks/format'

function Integrations() {
  const queryClient = useQueryClient()
  const [message, setMessage] = useState<string | null>(null)
  const integrations = useQuery({
    queryKey: ['admin', 'integrations'],
    queryFn: () => api.get<Integration[]>('/api/v1/admin/integrations'),
  })
  const test = useMutation({
    mutationFn: (id: string) => api.post<Integration>(`/api/v1/admin/integrations/${id}/test`),
    onSuccess: () => {
      setMessage('Connection test completed.')
      void queryClient.invalidateQueries({ queryKey: ['admin', 'integrations'] })
    },
    onError: (e: unknown) =>
      setMessage(e instanceof ApiError ? e.message : 'Connection test failed.'),
  })

  return (
    <Card title="Integrations">
      {message && <p role="status" className="mb-3 text-sm text-soc-muted">{message}</p>}
      {integrations.isPending ? (
        <Loading label="Loading integrations…" />
      ) : integrations.isError ? (
        <ErrorState message={integrations.error.message} onRetry={() => integrations.refetch()} />
      ) : integrations.data.length === 0 ? (
        <EmptyState message="No integrations configured. Demo mode uses synthetic telemetry." />
      ) : (
        <div className="overflow-x-auto">
          <table className="w-full min-w-[680px] text-sm">
            <thead>
              <tr className="border-b border-soc-border text-left text-soc-muted">
                <th className="py-2 pr-3">Name</th>
                <th className="py-2 pr-3">Type</th>
                <th className="py-2 pr-3">Health</th>
                <th className="py-2 pr-3">Last sync</th>
                <th className="py-2 pr-3">Last error</th>
                <th className="py-2">Action</th>
              </tr>
            </thead>
            <tbody>
              {integrations.data.map((i) => (
                <tr key={i.id} className="border-b border-soc-border/60">
                  <td className="py-2 pr-3 font-medium">{i.name}</td>
                  <td className="py-2 pr-3">{i.type}</td>
                  <td className="py-2 pr-3"><StatusBadge value={i.health} /></td>
                  <td className="whitespace-nowrap py-2 pr-3">
                    {formatDateTime(i.lastSyncUtc)}
                    <span className="block text-xs text-soc-muted">{timeAgo(i.lastSyncUtc)}</span>
                  </td>
                  <td className="max-w-xs truncate py-2 pr-3 text-red-300">{i.lastError ?? '—'}</td>
                  <td className="py-2">
                    <button
                      type="button" className={btnGhostCls}
                      disabled={test.isPending}
                      onClick={() => test.mutate(i.id)}
                    >
                      Test connection
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <p className="mt-3 text-xs text-soc-muted">
        Integration credentials are stored server-side only and are never shown in the browser.
      </p>
    </Card>
  )
}

function UserRow({ user }: { user: AdminUser }) {
  const queryClient = useQueryClient()
  const [roles, setRoles] = useState<Role[]>(user.roles)
  const [error, setError] = useState<string | null>(null)
  const dirty = roles.join(',') !== user.roles.join(',')

  const save = useMutation({
    mutationFn: (isActive: boolean) =>
      api.patch(`/api/v1/admin/users/${user.id}`, { isActive, roles }),
    onSuccess: () => {
      setError(null)
      void queryClient.invalidateQueries({ queryKey: ['admin', 'users'] })
    },
    onError: (e: unknown) =>
      setError(e instanceof ApiError ? e.message : 'Update failed.'),
  })

  function toggleRole(role: Role, checked: boolean) {
    setRoles((prev) => (checked ? [...prev, role] : prev.filter((r) => r !== role)))
  }

  return (
    <li className="rounded-lg border border-soc-border bg-soc-panel2 p-3">
      <div className="flex flex-wrap items-center gap-3">
        <span className="font-medium">{user.displayName}</span>
        <span className="text-sm text-soc-muted">{user.email}</span>
        <StatusBadge value={user.isActive ? 'Active' : 'Inactive'} />
        <span className="ml-auto flex gap-2">
          <button
            type="button" className={btnGhostCls}
            disabled={save.isPending || !dirty}
            onClick={() => save.mutate(user.isActive)}
          >
            Save roles
          </button>
          <button
            type="button" className={btnGhostCls}
            disabled={save.isPending}
            onClick={() => save.mutate(!user.isActive)}
          >
            {user.isActive ? 'Deactivate' : 'Activate'}
          </button>
        </span>
      </div>
      <fieldset className="mt-3">
        <legend className={labelCls}>Roles for {user.displayName}</legend>
        <div className="flex flex-wrap gap-3">
          {ALL_ROLES.map((role) => (
            <label key={role} className="flex items-center gap-1.5 text-sm">
              <input
                type="checkbox"
                checked={roles.includes(role)}
                onChange={(e) => toggleRole(role, e.target.checked)}
              />
              {role}
            </label>
          ))}
        </div>
      </fieldset>
      {error && <p role="alert" className="mt-2 text-sm text-red-300">{error}</p>}
    </li>
  )
}

function Users() {
  const users = useQuery({
    queryKey: ['admin', 'users'],
    queryFn: () => api.get<AdminUser[]>('/api/v1/admin/users'),
  })
  return (
    <Card title="Users & roles">
      {users.isPending ? (
        <Loading label="Loading users…" />
      ) : users.isError ? (
        <ErrorState message={users.error.message} onRetry={() => users.refetch()} />
      ) : users.data.length === 0 ? (
        <EmptyState message="No users found." />
      ) : (
        <ul className="space-y-3">
          {users.data.map((u) => <UserRow key={u.id} user={u} />)}
        </ul>
      )}
    </Card>
  )
}

export default function AdminPage() {
  return (
    <>
      <PageHeader title="Administration" subtitle="Integration health, user accounts and role assignments." />
      <div className="space-y-4">
        <Integrations />
        <Users />
      </div>
    </>
  )
}
