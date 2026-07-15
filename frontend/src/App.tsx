import { useEffect, useState, type FormEvent } from 'react'
import type { QueryClient } from '@tanstack/react-query'
import {
  ArrowRight,
  CalendarDays,
  ChartNoAxesColumnIncreasing,
  LayoutDashboard,
  Loader2,
  Trophy,
  Users,
  UserRound,
} from 'lucide-react'
import { Button } from '@/components/ui/button'
import {
  type AuthUser,
  getCurrentUser,
  login,
  logout,
  register,
  getMyProfile,
  setAuthErrorHandler,
} from '@/lib/api'
import { cn } from '@/lib/utils'
import { GamesPage } from '@/pages/GamesPage'
import { GroupsPage } from '@/pages/GroupsPage'
import { ProfilePage } from '@/pages/ProfilePage'

const routes = [
  {
    name: 'Dashboard',
    path: '#dashboard',
    icon: LayoutDashboard,
    description: 'Overview of upcoming games, availability, and recent activity.',
  },
  {
    name: 'Profile',
    path: '#profile',
    icon: UserRound,
    description: 'Player details, preferred positions, and ranking history.',
  },
  {
    name: 'Games',
    path: '#games',
    icon: Trophy,
    description: 'Host games, join open sessions, and enter results.',
  },
  {
    name: 'Groups',
    path: '#groups',
    icon: Users,
    description: 'Create recurring player groups and manage membership.',
  },
  {
    name: 'Schedule',
    path: '#schedule',
    icon: CalendarDays,
    description: 'Events and availability polls for upcoming play.',
  },
  {
    name: 'Rankings',
    path: '#rankings',
    icon: ChartNoAxesColumnIncreasing,
    description: 'Player ratings and balanced team generation inputs.',
  },
]

const developmentAccounts = [
  'test1@rosterup.local',
  'test2@rosterup.local',
  'test3@rosterup.local',
  'test4@rosterup.local',
  'test5@rosterup.local',
  'test6@rosterup.local',
  'test7@rosterup.local',
  'test8@rosterup.local',
  'test9@rosterup.local',
  'test10@rosterup.local',
  'test11@rosterup.local',
  'test12@rosterup.local',
  'test13@rosterup.local',
  'test14@rosterup.local',
  'test15@rosterup.local',
  'test16@rosterup.local',
  'test17@rosterup.local',
  'test18@rosterup.local',
  'test19@rosterup.local',
  'test20@rosterup.local',
  'test21@rosterup.local',
  'test22@rosterup.local',
  'test23@rosterup.local',
  'test24@rosterup.local',
]

const developmentPassword = 'Pass123!'

type AppProps = {
  queryClient: QueryClient
}

function App({ queryClient }: AppProps) {
  const [user, setUser] = useState<AuthUser | null>(null)
  const [sessionMessage, setSessionMessage] = useState<string | null>(null)
  const [isCheckingSession, setIsCheckingSession] = useState(true)

  useEffect(() => {
    setAuthErrorHandler(() => {
      queryClient.clear()
      setUser(null)
      setSessionMessage('Your session has expired. Sign in again to continue.')
    })

    return () => setAuthErrorHandler(null)
  }, [queryClient])

  useEffect(() => {
    getCurrentUser()
      .then(setUser)
      .finally(() => setIsCheckingSession(false))
  }, [])

  if (isCheckingSession) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-background text-muted-foreground">
        <Loader2 className="mr-2 size-5 animate-spin" aria-hidden="true" />
        Loading
      </div>
    )
  }

  if (!user) {
    return (
      <AuthPage
        sessionMessage={sessionMessage}
        onAuthenticated={(authenticatedUser) => {
          queryClient.clear()
          setSessionMessage(null)
          setUser(authenticatedUser)
        }}
      />
    )
  }

  return (
    <Dashboard
      queryClient={queryClient}
      user={user}
      onSignedOut={() => {
        queryClient.clear()
        setSessionMessage(null)
        setUser(null)
      }}
    />
  )
}

type AuthPageProps = {
  sessionMessage: string | null
  onAuthenticated: (user: AuthUser) => void
}

function AuthPage({ sessionMessage, onAuthenticated }: AuthPageProps) {
  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)
    setIsSubmitting(true)

    try {
      if (mode === 'register') {
        await register(email, password)
      }

      await login(email, password)
      const currentUser = await getCurrentUser()

      if (!currentUser) {
        throw new Error('Signed in, but user information could not be loaded.')
      }

      onAuthenticated(currentUser)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Authentication failed.')
    } finally {
      setIsSubmitting(false)
    }
  }

  return (
    <main className="flex min-h-screen bg-background">
      <section className="hidden flex-1 border-r border-border bg-primary px-10 py-12 text-primary-foreground lg:flex lg:flex-col lg:justify-between">
        <div>
          <p className="text-sm font-medium opacity-80">Roster Up</p>
          <h1 className="mt-4 max-w-xl text-4xl font-semibold leading-tight">
            Organize volleyball games, groups, rankings, and schedules.
          </h1>
        </div>
        <div className="grid max-w-xl grid-cols-2 gap-3 text-sm">
          {routes.slice(0, 4).map((route) => {
            const Icon = route.icon

            return (
              <div key={route.name} className="rounded-md bg-white/10 p-4">
                <Icon className="mb-3 size-5" aria-hidden="true" />
                <p className="font-medium">{route.name}</p>
              </div>
            )
          })}
        </div>
      </section>

      <section className="flex flex-1 items-center justify-center px-5 py-10">
        <div className="w-full max-w-md">
          <div className="mb-8">
            <p className="text-sm font-medium text-primary">Roster Up</p>
            <h2 className="mt-2 text-3xl font-semibold text-foreground">
              {mode === 'login' ? 'Sign in' : 'Create account'}
            </h2>
          </div>

          <form
            className="rounded-md border border-border bg-white p-5"
            onSubmit={handleSubmit}
          >
            <div className="grid gap-4">
              {sessionMessage && (
                <p className="rounded-md border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-800">
                  {sessionMessage}
                </p>
              )}

              <label className="grid gap-2 text-sm font-medium text-foreground">
                Email
                <input
                  className="h-11 rounded-md border border-border px-3 text-sm outline-none transition-colors focus:border-primary focus:ring-2 focus:ring-primary/20"
                  type="email"
                  autoComplete="email"
                  value={email}
                  onChange={(event) => setEmail(event.target.value)}
                  required
                />
              </label>

              <label className="grid gap-2 text-sm font-medium text-foreground">
                Password
                <input
                  className="h-11 rounded-md border border-border px-3 text-sm outline-none transition-colors focus:border-primary focus:ring-2 focus:ring-primary/20"
                  type="password"
                  autoComplete={
                    mode === 'login' ? 'current-password' : 'new-password'
                  }
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  required
                />
              </label>

              {import.meta.env.DEV && mode === 'login' && (
                <div className="grid gap-2 rounded-md border border-dashed border-border bg-muted/40 p-3">
                  <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
                    Dev accounts
                  </p>
                  <div className="grid grid-cols-2 gap-2">
                    {developmentAccounts.map((account) => (
                      <Button
                        key={account}
                        type="button"
                        variant="outline"
                        className="h-9 px-2 text-xs"
                        onClick={() => {
                          setEmail(account)
                          setPassword(developmentPassword)
                          setError(null)
                        }}
                      >
                        {account.replace('@rosterup.local', '')}
                      </Button>
                    ))}
                  </div>
                </div>
              )}

              {error && (
                <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
                  {error}
                </p>
              )}

              <Button type="submit" disabled={isSubmitting}>
                {isSubmitting && (
                  <Loader2 className="size-4 animate-spin" aria-hidden="true" />
                )}
                {mode === 'login' ? 'Sign in' : 'Create account'}
              </Button>

              <Button type="button" variant="outline" disabled>
                Continue with Google
              </Button>
            </div>
          </form>

          <div className="mt-5 flex items-center justify-center gap-2 text-sm text-muted-foreground">
            <span>
              {mode === 'login'
                ? 'Need an account?'
                : 'Already have an account?'}
            </span>
            <button
              className="font-medium text-primary"
              type="button"
              onClick={() => {
                setError(null)
                setMode(mode === 'login' ? 'register' : 'login')
              }}
            >
              {mode === 'login' ? 'Register' : 'Sign in'}
            </button>
          </div>
        </div>
      </section>
    </main>
  )
}

type DashboardProps = {
  queryClient: QueryClient
  user: AuthUser
  onSignedOut: () => void
}

function Dashboard({ queryClient, user, onSignedOut }: DashboardProps) {
  const [isSigningOut, setIsSigningOut] = useState(false)
  const [activePath, setActivePath] = useState('#dashboard')
  const [gamesInitialTab, setGamesInitialTab] = useState<'open' | 'hosted' | 'joined'>('open')
  const [currentProfile, setCurrentProfile] = useState<Awaited<
    ReturnType<typeof getMyProfile>
  > | null>(null)
  const activeRoute = routes.find((route) => route.path === activePath) ?? routes[0]

  useEffect(() => {
    getMyProfile()
      .then(setCurrentProfile)
      .catch(() => setCurrentProfile(null))
  }, [activePath])

  async function handleSignOut() {
    setIsSigningOut(true)

    try {
      await logout()
    } finally {
      queryClient.clear()
      setIsSigningOut(false)
      onSignedOut()
    }
  }

  return (
    <div className="min-h-screen bg-background">
      <div className="min-h-screen lg:pl-72">
        <aside className="border-b border-border bg-white px-5 py-4 lg:fixed lg:inset-y-0 lg:left-0 lg:z-30 lg:w-72 lg:border-b-0 lg:border-r">
          <div className="mb-6">
            <p className="text-sm font-medium text-muted-foreground">
              VolleyballApp
            </p>
            <h1 className="text-2xl font-semibold text-foreground">
              Roster Up
            </h1>
          </div>
          <nav className="grid gap-1 sm:grid-cols-2 lg:grid-cols-1">
            {routes.map((route) => {
              const Icon = route.icon
              const isActive = route.path === activePath

              return (
                <a
                  key={route.path}
                  href={route.path}
                  onClick={(event) => {
                    event.preventDefault()
                    setActivePath(route.path)
                  }}
                  className={cn(
                    'flex h-11 cursor-pointer items-center gap-3 rounded-md px-3 text-sm font-medium text-muted-foreground transition-all duration-200 ease-out hover:bg-muted hover:text-foreground hover:translate-x-0.5',
                    isActive && 'bg-muted text-foreground shadow-sm',
                  )}
                >
                  <Icon className="size-4" aria-hidden="true" />
                  {route.name}
                </a>
              )
            })}
          </nav>
        </aside>

        <main className="min-h-screen px-5 py-6 transition-all duration-300 ease-out sm:px-8 lg:px-10">
          <div className="mb-8 flex flex-col gap-4 border-b border-border pb-6 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <p className="text-sm font-medium text-primary">{user.email}</p>
              <h2 className="text-3xl font-semibold text-foreground">
                {activeRoute.name}
              </h2>
            </div>
            <div className="flex flex-wrap gap-2">
              <Button
                type="button"
                onClick={() => setActivePath('#games')}
              >
                Create game
              </Button>
              <Button
                type="button"
                variant="outline"
                onClick={handleSignOut}
                disabled={isSigningOut}
              >
                {isSigningOut ? 'Signing out' : 'Sign out'}
              </Button>
            </div>
          </div>

          <section
            key={activePath}
            className="page-enter"
          >
            {activePath === '#profile' ? (
              <ProfilePage />
            ) : activePath === '#games' ? (
              <GamesPage currentProfile={currentProfile} initialTab={gamesInitialTab} />
            ) : activePath === '#groups' ? (
              <GroupsPage
                currentProfile={currentProfile}
                onOpenGame={(tab) => {
                  setGamesInitialTab(tab)
                  setActivePath('#games')
                }}
              />
            ) : activePath === '#dashboard' ? (
              <DashboardCards onNavigate={setActivePath} />
            ) : (
              <EmptySection route={activeRoute} onNavigate={setActivePath} />
            )}
          </section>
        </main>
      </div>
    </div>
  )
}

function DashboardCards({
  onNavigate,
}: {
  onNavigate: (path: string) => void
}) {
  return (
    <section className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
      {routes.map((route) => {
        const Icon = route.icon

        return (
          <button
            id={route.path.slice(1)}
            key={route.path}
            type="button"
            onClick={() => onNavigate(route.path)}
            className="group cursor-pointer rounded-md border border-border bg-white p-5 text-left shadow-sm transition-all duration-200 ease-out hover:-translate-y-0.5 hover:border-primary/60 hover:shadow-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
          >
            <div className="mb-4 flex size-10 items-center justify-center rounded-md bg-muted text-primary transition-colors duration-200 group-hover:bg-primary group-hover:text-primary-foreground">
              <Icon className="size-5" aria-hidden="true" />
            </div>
            <div className="flex items-start justify-between gap-3">
              <h3 className="text-lg font-semibold text-foreground">
                {route.name}
              </h3>
              <ArrowRight
                className="mt-1 size-4 text-muted-foreground transition-transform duration-200 group-hover:translate-x-1 group-hover:text-primary"
                aria-hidden="true"
              />
            </div>
            <p className="mt-2 text-sm leading-6 text-muted-foreground">
              {route.description}
            </p>
          </button>
        )
      })}
    </section>
  )
}

function EmptySection({
  route,
  onNavigate,
}: {
  route: (typeof routes)[number]
  onNavigate: (path: string) => void
}) {
  const Icon = route.icon

  return (
    <div className="rounded-md border border-border bg-white p-8 shadow-sm">
      <div className="mb-4 flex size-11 items-center justify-center rounded-md bg-muted text-primary">
        <Icon className="size-5" aria-hidden="true" />
      </div>
      <h3 className="text-xl font-semibold text-foreground">{route.name}</h3>
      <p className="mt-2 max-w-xl text-sm leading-6 text-muted-foreground">
        {route.description}
      </p>
      <Button
        className="mt-5"
        type="button"
        variant="outline"
        onClick={() => onNavigate('#dashboard')}
      >
        Back to dashboard
      </Button>
    </div>
  )
}

export default App
