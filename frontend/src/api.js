const TOKEN_KEY = 'ninecafe_token'
const USER_KEY = 'ninecafe_user'

export function getSession() {
  try {
    const token = localStorage.getItem(TOKEN_KEY)
    const userRaw = localStorage.getItem(USER_KEY)
    if (!token || !userRaw) return null
    return { token, user: JSON.parse(userRaw) }
  } catch {
    return null
  }
}

export function saveSession(authResponse) {
  localStorage.setItem(TOKEN_KEY, authResponse.token)
  localStorage.setItem(
    USER_KEY,
    JSON.stringify({
      userId: authResponse.userId,
      username: authResponse.username,
      fullName: authResponse.fullName,
      role: authResponse.role,
      permissions: authResponse.permissions || [],
    })
  )
}

export function clearSession() {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
}

export async function apiRequest(path, options = {}) {
  const session = getSession()
  const headers = {
    'Content-Type': 'application/json',
    ...(options.headers || {}),
  }

  if (session?.token) {
    headers.Authorization = `Bearer ${session.token}`
  }

  let response
  try {
    response = await fetch(`/api${path}`, {
      ...options,
      headers,
    })
  } catch {
    throw new Error('Cannot reach API at /api (expected NineCafeWebApi on http://localhost:5275).')
  }

  if (response.status === 204) {
    return null
  }

  const text = await response.text()
  let data = null
  try {
    data = text ? JSON.parse(text) : null
  } catch {
    data = { message: text }
  }

  if (!response.ok) {
    const message =
      data?.message ||
      data?.title ||
      (data?.errors ? Object.values(data.errors).flat().join(' ') : null) ||
      `Request failed (${response.status})`
    const err = new Error(message)
    err.status = response.status
    throw err
  }

  return data
}
