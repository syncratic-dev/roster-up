const apiBaseUrl = import.meta.env.VITE_API_BASE_URL ?? ''

type RequestOptions = {
  method?: string
  body?: unknown
  handleAuthError?: boolean
}

type AuthErrorHandler = () => void

let authErrorHandler: AuthErrorHandler | null = null

export function setAuthErrorHandler(handler: AuthErrorHandler | null) {
  authErrorHandler = handler
}

export type AuthUser = {
  email: string
  isEmailConfirmed: boolean
}

export type PlayerProfile = {
  id: string
  applicationUserId: string
  displayName: string
  location: string | null
  bio: string | null
  createdAtUtc: string
  updatedAtUtc: string
}

export type SavePlayerProfileRequest = {
  displayName: string
  location: string | null
  bio: string | null
}

export type GameStatus =
  | 'Open'
  | 'Locked'
  | 'InProgress'
  | 'Completed'
  | 'Cancelled'

export type GameVisibility = 'Public' | 'Unlisted' | 'Private'

export type GameScoreLineResult = 'Win' | 'Loss'

export type GameParticipantStatus =
  | 'Joined'
  | 'Left'
  | 'Removed'
  | 'NoShow'
  | 'Attending'
  | 'NotAttending'

export type GroupRole = 'Owner' | 'Member'

export type GameProfile = {
  id: string
  displayName: string
}

export type GameParticipant = {
  id: string
  playerProfileId: string
  displayName: string
  location: string | null
  status: GameParticipantStatus
  joinedAtUtc: string
  updatedAtUtc: string
}

export type GameSummary = {
  id: string
  groupId: string | null
  groupName: string | null
  title: string
  location: string
  scheduledStartUtc: string
  status: GameStatus
  visibility: GameVisibility
  participantCount: number
  currentPlayers: number
  maxPlayers: number
  isFull: boolean
  canJoin: boolean
  result: GameResult | null
}

export type GameDetails = {
  id: string
  hostProfileId: string
  groupId: string | null
  groupName: string | null
  title: string
  location: string
  scheduledStartUtc: string
  notes: string | null
  maxPlayers: number
  joinCode: string
  status: GameStatus
  visibility: GameVisibility
  startedAtUtc: string | null
  completedAtUtc: string | null
  createdAtUtc: string
  updatedAtUtc: string
  participantCount: number
  currentPlayers: number
  isFull: boolean
  canJoin: boolean
  isHost: boolean
  isJoined: boolean
  host: GameProfile
  participants: GameParticipant[]
  result: GameResult | null
}

export type GameResult = {
  id: string
  recordedByProfileId: string
  createdAtUtc: string
  scoreLines: GameScoreLine[]
}

export type GameScoreLine = {
  id: string
  teamId: string | null
  displayLabel: string
  score: number
  result: GameScoreLineResult
  sortOrder: number
}

export type CreateGameRequest = {
  title: string
  location: string
  scheduledStartUtc: string
  notes: string | null
  maxPlayers: number
  visibility: GameVisibility
}

export type UpdateGameRequest = CreateGameRequest

export type CompleteGameRequest = {
  scoreLines: {
    teamId: string | null
    displayLabel: string
    score: number
    result: GameScoreLineResult
    sortOrder: number
  }[]
}

export type GroupMember = {
  id: string
  playerProfileId: string
  displayName: string
  location: string | null
  role: GroupRole
  joinedAtUtc: string
}

export type GroupSummary = {
  id: string
  name: string
  description: string | null
  joinCode: string
  currentUserRole: GroupRole
  memberCount: number
}

export type GroupDetails = {
  id: string
  ownerProfileId: string
  name: string
  description: string | null
  joinCode: string
  currentUserRole: GroupRole
  createdAtUtc: string
  updatedAtUtc: string
  members: GroupMember[]
  games: GameSummary[]
}

export type CreateGroupRequest = {
  name: string
  description: string | null
}

export type CreateGroupGameRequest = {
  title: string
  location: string
  scheduledStartUtc: string
  notes: string | null
  maxPlayers: number
  visibility: Exclude<GameVisibility, 'Public'>
}

async function request<T>(path: string, options: RequestOptions = {}) {
  const response = await fetch(`${apiBaseUrl}${path}`, {
    method: options.method ?? 'GET',
    credentials: 'include',
    headers:
      options.body === undefined
        ? undefined
        : {
            'Content-Type': 'application/json',
          },
    body: options.body === undefined ? undefined : JSON.stringify(options.body),
  })

  if (!response.ok) {
    if (
      options.handleAuthError !== false &&
      (response.status === 401 || response.status === 403)
    ) {
      authErrorHandler?.()
    }

    throw new ApiError(await getErrorMessage(response), response.status)
  }

  if (response.status === 204) {
    return undefined as T
  }

  const text = await response.text()
  if (!text) {
    return undefined as T
  }

  return JSON.parse(text) as T
}

async function getErrorMessage(response: Response) {
  const fallback = `Request failed with status ${response.status}`

  try {
    const payload = (await response.json()) as {
      title?: string
      detail?: string
      errors?: Record<string, string[]>
    }

    if (payload.detail) {
      return payload.detail
    }

    if (payload.errors) {
      const messages = Object.values(payload.errors).flat()
      if (messages.length > 0) {
        return messages.join(' ')
      }
    }

    return payload.title ?? fallback
  } catch {
    return fallback
  }
}

export async function getCurrentUser() {
  try {
    return await request<AuthUser>('/api/auth/me', { handleAuthError: false })
  } catch {
    return null
  }
}

export function login(email: string, password: string) {
  return request<void>('/api/auth/login?useCookies=true', {
    method: 'POST',
    handleAuthError: false,
    body: {
      email,
      password,
    },
  })
}

export async function register(email: string, password: string) {
  await request<void>('/api/auth/register', {
    method: 'POST',
    handleAuthError: false,
    body: {
      email,
      password,
    },
  })
}

export function logout() {
  return request<void>('/api/auth/logout', {
    method: 'POST',
    handleAuthError: false,
    body: {},
  })
}

export async function getMyProfile() {
  try {
    return await request<PlayerProfile>('/api/profiles/me')
  } catch (error) {
    if (error instanceof ApiError && error.status === 404) {
      return null
    }

    throw error
  }
}

export function saveMyProfile(requestBody: SavePlayerProfileRequest) {
  return request<PlayerProfile>('/api/profiles/me', {
    method: 'PUT',
    body: requestBody,
  })
}

export function listGames() {
  return request<GameSummary[]>('/api/games')
}

export function listHostedGames() {
  return request<GameSummary[]>('/api/games/hosted')
}

export function listJoinedGames() {
  return request<GameSummary[]>('/api/games/joined')
}

export function getGame(id: string) {
  return request<GameDetails>(`/api/games/${id}`)
}

export function getGameByCode(joinCode: string) {
  return request<GameDetails>(`/api/games/code/${joinCode}`)
}

export function createGame(requestBody: CreateGameRequest) {
  return request<GameDetails>('/api/games', {
    method: 'POST',
    body: requestBody,
  })
}

export function updateGame(id: string, requestBody: UpdateGameRequest) {
  return request<GameDetails>(`/api/games/${id}`, {
    method: 'PUT',
    body: requestBody,
  })
}

export function joinGameByCode(joinCode: string) {
  return request<GameDetails>('/api/games/join', {
    method: 'POST',
    body: {
      joinCode,
    },
  })
}

export function joinGame(id: string) {
  return request<GameDetails>(`/api/games/${id}/join`, {
    method: 'POST',
    body: {},
  })
}

export function listGameParticipants(id: string) {
  return request<GameParticipant[]>(`/api/games/${id}/participants`)
}

export function leaveGame(id: string) {
  return request<GameDetails>(`/api/games/${id}/leave`, {
    method: 'POST',
    body: {},
  })
}

export function setGameAttendance(
  id: string,
  status: Extract<GameParticipantStatus, 'Attending' | 'NotAttending'>,
) {
  return request<GameDetails>(`/api/games/${id}/attendance`, {
    method: 'POST',
    body: {
      status,
    },
  })
}

export function removeGameParticipant(id: string, playerProfileId: string) {
  return request<GameDetails>(`/api/games/${id}/participants/${playerProfileId}`, {
    method: 'DELETE',
  })
}

export function markGameParticipantNoShow(id: string, playerProfileId: string) {
  return request<GameDetails>(
    `/api/games/${id}/participants/${playerProfileId}/no-show`,
    {
      method: 'POST',
      body: {},
    },
  )
}

export function lockGame(id: string) {
  return request<GameDetails>(`/api/games/${id}/lock`, {
    method: 'POST',
    body: {},
  })
}

export function unlockGame(id: string) {
  return request<GameDetails>(`/api/games/${id}/unlock`, {
    method: 'POST',
    body: {},
  })
}

export function startGame(id: string) {
  return request<GameDetails>(`/api/games/${id}/start`, {
    method: 'POST',
    body: {},
  })
}

export function completeGame(id: string, requestBody: CompleteGameRequest) {
  return request<GameDetails>(`/api/games/${id}/complete`, {
    method: 'POST',
    body: requestBody,
  })
}

export function cancelGame(id: string) {
  return request<GameDetails>(`/api/games/${id}/cancel`, {
    method: 'POST',
    body: {},
  })
}

export function recycleGameJoinCode(id: string) {
  return request<GameDetails>(`/api/games/${id}/join-code/recycle`, {
    method: 'POST',
    body: {},
  })
}

export function listGroups() {
  return request<GroupSummary[]>('/api/groups')
}

export function getGroup(id: string) {
  return request<GroupDetails>(`/api/groups/${id}`)
}

export function createGroup(requestBody: CreateGroupRequest) {
  return request<GroupDetails>('/api/groups', {
    method: 'POST',
    body: requestBody,
  })
}

export function joinGroupByCode(joinCode: string) {
  return request<GroupDetails>('/api/groups/join-by-code', {
    method: 'POST',
    body: {
      joinCode,
    },
  })
}

export function createGroupGame(
  groupId: string,
  requestBody: CreateGroupGameRequest,
) {
  return request<GameDetails>(`/api/groups/${groupId}/games`, {
    method: 'POST',
    body: requestBody,
  })
}

export function recycleGroupJoinCode(groupId: string) {
  return request<GroupDetails>(`/api/groups/${groupId}/join-code/recycle`, {
    method: 'POST',
    body: {},
  })
}

export function leaveGroup(groupId: string) {
  return request<void>(`/api/groups/${groupId}/leave`, {
    method: 'POST',
    body: {},
  })
}

export function removeGroupMember(groupId: string, playerProfileId: string) {
  return request<GroupDetails>(
    `/api/groups/${groupId}/members/${playerProfileId}`,
    {
      method: 'DELETE',
    },
  )
}

class ApiError extends Error {
  public readonly status: number

  constructor(message: string, status: number) {
    super(message)
    this.status = status
  }
}
