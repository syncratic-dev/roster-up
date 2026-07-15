import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  CalendarDays,
  CheckCircle2,
  Clock,
  Eye,
  Loader2,
  Lock,
  LogOut,
  MapPin,
  Play,
  Plus,
  RefreshCw,
  Search,
  Ticket,
  Trophy,
  Unlock,
  Users,
  XCircle,
} from "lucide-react";
import { useMemo, useState, type ReactNode } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { Textarea } from "@/components/ui/textarea";
import {
  cancelGame,
  completeGame,
  createGame,
  getGame,
  joinGame,
  joinGameByCode,
  leaveGame,
  listGames,
  listHostedGames,
  listJoinedGames,
  lockGame,
  markGameParticipantNoShow,
  removeGameParticipant,
  recycleGameJoinCode,
  setGameAttendance,
  startGame,
  unlockGame,
  type CompleteGameRequest,
  type CreateGameRequest,
  type GameDetails,
  type GameParticipantStatus,
  type GameStatus,
  type GameSummary,
  type GameVisibility,
  type PlayerProfile,
} from "@/lib/api";
import { cn } from "@/lib/utils";

const visibilityValues = ["Public", "Unlisted", "Private"] as const;

const createGameSchema = z.object({
  title: z.string().trim().min(3, "Title must be at least 3 characters.").max(100, "Title must be 100 characters or fewer."),
  location: z.string().trim().min(3, "Location must be at least 3 characters.").max(160, "Location must be 160 characters or fewer."),
  scheduledStartLocal: z.string().min(1, "Start time is required."),
  maxPlayers: z.number().int().min(2, "Use at least 2 players.").max(100, "Use 100 players or fewer."),
  visibility: z.enum(visibilityValues),
  notes: z.string().trim().max(1000, "Notes must be 1000 characters or fewer.").optional().or(z.literal("")),
});

const joinSchema = z.object({
  joinCode: z.string().trim().min(6, "Join code must be 6 characters.").max(6, "Join code must be 6 characters."),
});

const completeSchema = z
  .object({
    teamALabel: z.string().trim().min(1, "Team A label is required.").max(80),
    teamAScore: z.number().int().min(0, "Score cannot be negative."),
    teamBLabel: z.string().trim().min(1, "Team B label is required.").max(80),
    teamBScore: z.number().int().min(0, "Score cannot be negative."),
  })
  .refine((values) => values.teamALabel.trim().toLowerCase() !== values.teamBLabel.trim().toLowerCase(), {
    message: "Score labels must be unique.",
    path: ["teamBLabel"],
  })
  .refine((values) => values.teamAScore !== values.teamBScore, {
    message: "Volleyball results require a winner.",
    path: ["teamBScore"],
  });

type CreateGameFormValues = z.infer<typeof createGameSchema>;
type JoinFormValues = z.infer<typeof joinSchema>;
type CompleteFormValues = z.infer<typeof completeSchema>;
type GamesTab = "create" | "open" | "hosted" | "joined";

type GamesPageProps = {
  currentProfile: PlayerProfile | null | undefined;
  initialTab?: Exclude<GamesTab, "create">;
};

const defaultCreateValues: CreateGameFormValues = {
  title: "",
  location: "",
  scheduledStartLocal: "",
  maxPlayers: 8,
  visibility: "Public",
  notes: "",
};

const defaultCompleteValues: CompleteFormValues = {
  teamALabel: "Team A",
  teamAScore: 25,
  teamBLabel: "Team B",
  teamBScore: 0,
};

export function GamesPage({ currentProfile, initialTab = "open" }: GamesPageProps) {
  const queryClient = useQueryClient();
  const [activeTab, setActiveTab] = useState<GamesTab>(initialTab);
  const [selectedGameIdOverride, setSelectedGameIdOverride] = useState<string | null>(null);
  const [isCompleteDialogOpen, setIsCompleteDialogOpen] = useState(false);
  const [isUnlockConfirmOpen, setIsUnlockConfirmOpen] = useState(false);
  const [isJoinCodeDialogOpen, setIsJoinCodeDialogOpen] = useState(false);

  const openGamesQuery = useQuery({ queryKey: ["games", "open"], queryFn: listGames });
  const hostedGamesQuery = useQuery({ queryKey: ["games", "hosted"], queryFn: listHostedGames });
  const joinedGamesQuery = useQuery({ queryKey: ["games", "joined"], queryFn: listJoinedGames });

  const selectedList = activeTab === "hosted"
    ? hostedGamesQuery.data
    : activeTab === "joined"
      ? joinedGamesQuery.data
      : openGamesQuery.data;
  const selectedGameId = selectedGameIdOverride ?? selectedList?.[0]?.id ?? null;
  const selectedGameQuery = useQuery({
    queryKey: ["games", selectedGameId],
    queryFn: () => getGame(selectedGameId ?? ""),
    enabled: selectedGameId !== null,
  });

  const createForm = useForm<CreateGameFormValues>({ resolver: zodResolver(createGameSchema), defaultValues: defaultCreateValues });
  const joinForm = useForm<JoinFormValues>({ resolver: zodResolver(joinSchema), defaultValues: { joinCode: "" } });
  const completeForm = useForm<CompleteFormValues>({ resolver: zodResolver(completeSchema), defaultValues: defaultCompleteValues });

  const invalidateGameLists = () => {
    queryClient.invalidateQueries({ queryKey: ["games", "open"] });
    queryClient.invalidateQueries({ queryKey: ["games", "hosted"] });
    queryClient.invalidateQueries({ queryKey: ["games", "joined"] });
  };

  const cacheGame = (game: GameDetails) => {
    invalidateGameLists();
    queryClient.setQueryData(["games", game.id], game);
    setSelectedGameIdOverride(game.id);
  };

  const createMutation = useMutation({
    mutationFn: createGame,
    onSuccess: (game) => {
      cacheGame(game);
      setActiveTab("hosted");
      createForm.reset(defaultCreateValues);
    },
  });
  const joinCodeMutation = useMutation({
    mutationFn: joinGameByCode,
    onSuccess: (game) => {
      cacheGame(game);
      setActiveTab("joined");
      setIsJoinCodeDialogOpen(false);
      joinForm.reset({ joinCode: "" });
    },
  });
  const joinMutation = useMutation({
    mutationFn: joinGame,
    onSuccess: (game) => {
      cacheGame(game);
      setActiveTab("joined");
    },
  });
  const leaveMutation = useMutation({
    mutationFn: leaveGame,
    onSuccess: (game) => {
      cacheGame(game);
      setSelectedGameIdOverride(null);
      setActiveTab("joined");
    },
  });
  const participantMutation = useMutation({
    mutationFn: async ({
      id,
      playerProfileId,
      action,
    }: {
      id: string;
      playerProfileId: string;
      action: "remove" | "no-show";
    }) => {
      if (action === "remove") {
        return removeGameParticipant(id, playerProfileId);
      }

      return markGameParticipantNoShow(id, playerProfileId);
    },
    onSuccess: (game) => {
      cacheGame(game);
    },
  });
  const attendanceMutation = useMutation({
    mutationFn: ({ id, status }: { id: string; status: "Attending" | "NotAttending" }) =>
      setGameAttendance(id, status),
    onSuccess: (game) => {
      cacheGame(game);
    },
  });
  const actionMutation = useMutation({
    mutationFn: async ({ id, action }: { id: string; action: "lock" | "unlock" | "start" | "cancel" | "recycle-code" }) => {
      if (action === "lock") return lockGame(id);
      if (action === "unlock") return unlockGame(id);
      if (action === "start") return startGame(id);
      if (action === "recycle-code") return recycleGameJoinCode(id);
      return cancelGame(id);
    },
    onSuccess: (game) => {
      cacheGame(game);
      setIsUnlockConfirmOpen(false);
    },
  });
  const completeMutation = useMutation({
    mutationFn: ({ id, request }: { id: string; request: CompleteGameRequest }) => completeGame(id, request),
    onSuccess: (game) => {
      cacheGame(game);
      setIsCompleteDialogOpen(false);
      completeForm.reset(defaultCompleteValues);
    },
  });

  const selectedGame = selectedGameQuery.data;
  const isHost = selectedGame?.isHost ?? false;
  const profileMessage = currentProfile ? null : "Create your player profile before hosting or joining games.";

  function handleCreate(values: CreateGameFormValues) {
    const request: CreateGameRequest = {
      title: values.title,
      location: values.location,
      scheduledStartUtc: new Date(values.scheduledStartLocal).toISOString(),
      notes: values.notes || null,
      maxPlayers: values.maxPlayers,
      visibility: values.visibility,
    };

    createMutation.mutate(request);
  }

  function handleJoinByCode(values: JoinFormValues) {
    joinCodeMutation.mutate(values.joinCode);
  }

  function handleComplete(values: CompleteFormValues) {
    if (!selectedGame) return;

    const teamAWins = values.teamAScore > values.teamBScore;
    completeMutation.mutate({
      id: selectedGame.id,
      request: {
        scoreLines: [
          { teamId: null, displayLabel: values.teamALabel, score: values.teamAScore, result: teamAWins ? "Win" : "Loss", sortOrder: 1 },
          { teamId: null, displayLabel: values.teamBLabel, score: values.teamBScore, result: teamAWins ? "Loss" : "Win", sortOrder: 2 },
        ],
      },
    });
  }

  const openGames = useMemo(() => openGamesQuery.data ?? [], [openGamesQuery.data]);
  const hostedGames = useMemo(() => hostedGamesQuery.data ?? [], [hostedGamesQuery.data]);
  const joinedGames = useMemo(() => joinedGamesQuery.data ?? [], [joinedGamesQuery.data]);
  const detailsError = selectedGameQuery.error ?? actionMutation.error ?? completeMutation.error ?? leaveMutation.error ?? participantMutation.error ?? attendanceMutation.error;

  return (
    <div className="grid gap-6">
      {profileMessage && (
        <p className="rounded-md border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-800">{profileMessage}</p>
      )}

      <Tabs
        value={activeTab}
        onValueChange={(value) => {
          setActiveTab(value as GamesTab);
          setSelectedGameIdOverride(null);
        }}
        className="grid w-full gap-4"
      >
        <TabsList className="w-full justify-start overflow-x-auto sm:w-fit">
          <TabsTrigger value="create">Create Game</TabsTrigger>
          <TabsTrigger value="open">Open Games</TabsTrigger>
          <TabsTrigger value="hosted">Hosted Games</TabsTrigger>
          <TabsTrigger value="joined">Joined Games</TabsTrigger>
        </TabsList>

        <TabsContent value="create">
          <CreateGameForm
            form={createForm}
            currentProfile={currentProfile}
            isSubmitting={createMutation.isPending}
            error={createMutation.error}
            onSubmit={createForm.handleSubmit(handleCreate)}
          />
        </TabsContent>

        <TabsContent value="open">
          <GameCollectionView
            title="Open games"
            games={openGames}
            isLoading={openGamesQuery.isLoading}
            selectedGameId={selectedGameId}
            selectedGame={selectedGame}
            selectedGameIsLoading={selectedGameQuery.isLoading}
            detailsError={detailsError}
            emptyMessage="No public open games yet."
            toolbar={
              <Button type="button" variant="outline" onClick={() => setIsJoinCodeDialogOpen(true)}>
                <Ticket className="size-4" aria-hidden="true" />
                Join by code
              </Button>
            }
            renderCardAction={(game) => (
              <Button
                type="button"
                disabled={!currentProfile || !game.canJoin || joinMutation.isPending}
                onClick={() => joinMutation.mutate(game.id)}
              >
                {joinMutation.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <Plus className="size-4" aria-hidden="true" />}
                Join
              </Button>
            )}
            onSelectGame={setSelectedGameIdOverride}
            isHost={isHost}
            isActionPending={actionMutation.isPending}
            isJoining={joinMutation.isPending}
            onJoin={() => selectedGame && joinMutation.mutate(selectedGame.id)}
            onHostAction={(action) => selectedGame && actionMutation.mutate({ id: selectedGame.id, action })}
            onRequestUnlock={() => setIsUnlockConfirmOpen(true)}
            onRequestComplete={() => setIsCompleteDialogOpen(true)}
            isParticipantActionPending={participantMutation.isPending}
            isAttendancePending={attendanceMutation.isPending}
            currentProfileId={currentProfile?.id}
            onAttendanceChange={(status) =>
              selectedGame && attendanceMutation.mutate({ id: selectedGame.id, status })
            }
            onParticipantAction={(playerProfileId, action) =>
              selectedGame && participantMutation.mutate({ id: selectedGame.id, playerProfileId, action })
            }
          />
        </TabsContent>

        <TabsContent value="hosted">
          <GameCollectionView
            title="Hosted games"
            games={hostedGames}
            isLoading={hostedGamesQuery.isLoading}
            selectedGameId={selectedGameId}
            selectedGame={selectedGame}
            selectedGameIsLoading={selectedGameQuery.isLoading}
            detailsError={detailsError}
            emptyMessage="You have not hosted any games yet."
            onSelectGame={setSelectedGameIdOverride}
            isHost={isHost}
            isActionPending={actionMutation.isPending}
            isJoining={joinMutation.isPending}
            onJoin={() => selectedGame && joinMutation.mutate(selectedGame.id)}
            onHostAction={(action) => selectedGame && actionMutation.mutate({ id: selectedGame.id, action })}
            onRequestUnlock={() => setIsUnlockConfirmOpen(true)}
            onRequestComplete={() => setIsCompleteDialogOpen(true)}
            isParticipantActionPending={participantMutation.isPending}
            isAttendancePending={attendanceMutation.isPending}
            currentProfileId={currentProfile?.id}
            onAttendanceChange={(status) =>
              selectedGame && attendanceMutation.mutate({ id: selectedGame.id, status })
            }
            onParticipantAction={(playerProfileId, action) =>
              selectedGame && participantMutation.mutate({ id: selectedGame.id, playerProfileId, action })
            }
          />
        </TabsContent>

        <TabsContent value="joined">
          <GameCollectionView
            title="Joined games"
            games={joinedGames}
            isLoading={joinedGamesQuery.isLoading}
            selectedGameId={selectedGameId}
            selectedGame={selectedGame}
            selectedGameIsLoading={selectedGameQuery.isLoading}
            detailsError={detailsError}
            emptyMessage="You have not joined any games yet."
            onSelectGame={setSelectedGameIdOverride}
            isHost={isHost}
            isActionPending={actionMutation.isPending}
            isJoining={joinMutation.isPending}
            onJoin={() => selectedGame && joinMutation.mutate(selectedGame.id)}
            onHostAction={(action) => selectedGame && actionMutation.mutate({ id: selectedGame.id, action })}
            onRequestUnlock={() => setIsUnlockConfirmOpen(true)}
            onRequestComplete={() => setIsCompleteDialogOpen(true)}
            isParticipantActionPending={participantMutation.isPending}
            isAttendancePending={attendanceMutation.isPending}
            currentProfileId={currentProfile?.id}
            onAttendanceChange={(status) =>
              selectedGame && attendanceMutation.mutate({ id: selectedGame.id, status })
            }
            onParticipantAction={(playerProfileId, action) =>
              selectedGame && participantMutation.mutate({ id: selectedGame.id, playerProfileId, action })
            }
            canLeave
            isLeaving={leaveMutation.isPending}
            onLeave={() => selectedGame && leaveMutation.mutate(selectedGame.id)}
          />
        </TabsContent>
      </Tabs>

      {selectedGame && isCompleteDialogOpen && (
        <CompleteGameDialog
          form={completeForm}
          isSubmitting={completeMutation.isPending}
          error={completeMutation.error}
          onCancel={() => setIsCompleteDialogOpen(false)}
          onSubmit={completeForm.handleSubmit(handleComplete)}
        />
      )}

      {selectedGame && isUnlockConfirmOpen && (
        <ConfirmDialog
          title="Reopen locked game?"
          body="Players will be able to join again if the game is open and has available spots."
          confirmLabel="Unlock game"
          isSubmitting={actionMutation.isPending}
          error={actionMutation.error}
          onCancel={() => setIsUnlockConfirmOpen(false)}
          onConfirm={() => actionMutation.mutate({ id: selectedGame.id, action: "unlock" })}
        />
      )}

      {isJoinCodeDialogOpen && (
        <JoinCodeDialog
          form={joinForm}
          isSubmitting={joinCodeMutation.isPending}
          error={joinCodeMutation.error}
          onCancel={() => setIsJoinCodeDialogOpen(false)}
          onSubmit={joinForm.handleSubmit(handleJoinByCode)}
        />
      )}
    </div>
  );
}

function CreateGameForm({
  form,
  currentProfile,
  isSubmitting,
  error,
  onSubmit,
}: {
  form: ReturnType<typeof useForm<CreateGameFormValues>>;
  currentProfile: PlayerProfile | null | undefined;
  isSubmitting: boolean;
  error: unknown;
  onSubmit: () => void;
}) {
  const disabled = !currentProfile || isSubmitting;

  return (
    <form className="rounded-md border border-border bg-white p-5" onSubmit={onSubmit}>
      <div className="mb-4 flex items-center gap-2">
        <Plus className="size-5 text-primary" aria-hidden="true" />
        <h3 className="text-lg font-semibold text-foreground">Create game</h3>
      </div>
      <div className="grid gap-4">
        <FieldError message={error} />
        <TextField id="game-title" label="Title">
          <Input id="game-title" disabled={disabled} {...form.register("title")} />
          <FormError message={form.formState.errors.title?.message} />
        </TextField>
        <TextField id="game-location" label="Location">
          <Input id="game-location" disabled={disabled} {...form.register("location")} />
          <FormError message={form.formState.errors.location?.message} />
        </TextField>
        <div className="grid gap-4 sm:grid-cols-2">
          <TextField id="game-start" label="Start">
            <Input id="game-start" type="datetime-local" disabled={disabled} {...form.register("scheduledStartLocal")} />
            <FormError message={form.formState.errors.scheduledStartLocal?.message} />
          </TextField>
          <TextField id="game-max" label="Max players">
            <Input id="game-max" type="number" min={2} max={100} disabled={disabled} {...form.register("maxPlayers", { valueAsNumber: true })} />
            <FormError message={form.formState.errors.maxPlayers?.message} />
          </TextField>
        </div>
        <div className="grid gap-2">
          <Label htmlFor="game-visibility">Visibility</Label>
          <select
            id="game-visibility"
            className="h-11 rounded-md border border-border bg-white px-3 text-sm outline-none transition-colors focus:border-primary focus:ring-2 focus:ring-primary/20"
            disabled={disabled}
            {...form.register("visibility")}
          >
            <option value="Public">Public</option>
            <option value="Unlisted">Unlisted</option>
            <option value="Private">Private</option>
          </select>
          <FormError message={form.formState.errors.visibility?.message} />
        </div>
        <div className="grid gap-2">
          <Label htmlFor="game-notes">Notes</Label>
          <Textarea id="game-notes" disabled={disabled} {...form.register("notes")} />
          <FormError message={form.formState.errors.notes?.message} />
        </div>
        <Button type="submit" disabled={disabled}>
          {isSubmitting ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <CalendarDays className="size-4" aria-hidden="true" />}
          Create game
        </Button>
      </div>
    </form>
  );
}

function GameCollectionView({
  title,
  games,
  isLoading,
  selectedGameId,
  selectedGame,
  selectedGameIsLoading,
  detailsError,
  emptyMessage,
  toolbar,
  renderCardAction,
  onSelectGame,
  isHost,
  isActionPending,
  isJoining,
  onJoin,
  onHostAction,
  onRequestUnlock,
  onRequestComplete,
  isParticipantActionPending,
  isAttendancePending,
  currentProfileId,
  onAttendanceChange,
  onParticipantAction,
  canLeave = false,
  isLeaving = false,
  onLeave,
}: {
  title: string;
  games: GameSummary[];
  isLoading: boolean;
  selectedGameId: string | null;
  selectedGame: GameDetails | undefined;
  selectedGameIsLoading: boolean;
  detailsError: unknown;
  emptyMessage: string;
  toolbar?: ReactNode;
  renderCardAction?: (game: GameSummary) => ReactNode;
  onSelectGame: (id: string) => void;
  isHost: boolean;
  isActionPending: boolean;
  isJoining: boolean;
  onJoin: () => void;
  onHostAction: (action: "lock" | "start" | "cancel" | "recycle-code") => void;
  onRequestUnlock: () => void;
  onRequestComplete: () => void;
  isParticipantActionPending: boolean;
  isAttendancePending: boolean;
  currentProfileId: string | undefined;
  onAttendanceChange: (status: "Attending" | "NotAttending") => void;
  onParticipantAction: (playerProfileId: string, action: "remove" | "no-show") => void;
  canLeave?: boolean;
  isLeaving?: boolean;
  onLeave?: () => void;
}) {
  return (
    <section className="grid gap-5 xl:grid-cols-[minmax(0,1fr)_24rem]">
      <div>
        <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
          <h3 className="text-lg font-semibold text-foreground">{title}</h3>
          <div className="flex items-center gap-2">
            {isLoading && <Loader2 className="size-4 animate-spin text-muted-foreground" aria-hidden="true" />}
            {toolbar}
          </div>
        </div>
        <div className="grid gap-3">
          {games.map((game) => (
            <GameCard
              key={game.id}
              game={game}
              isSelected={selectedGameId === game.id}
              action={renderCardAction?.(game)}
              onSelect={() => onSelectGame(game.id)}
            />
          ))}
          {!isLoading && games.length === 0 && (
            <p className="rounded-md border border-border bg-white px-4 py-6 text-sm text-muted-foreground">{emptyMessage}</p>
          )}
        </div>
      </div>
      <aside className="rounded-md border border-border bg-white p-5 shadow-sm transition-all duration-200 ease-out xl:sticky xl:top-6 xl:self-start">
        <GameDetailsPanel
          game={selectedGame}
          isLoading={selectedGameIsLoading}
          isHost={isHost}
          isActionPending={isActionPending}
          isJoining={isJoining}
          onJoin={onJoin}
          onAction={onHostAction}
          onRequestUnlock={onRequestUnlock}
          onRequestComplete={onRequestComplete}
          isParticipantActionPending={isParticipantActionPending}
          isAttendancePending={isAttendancePending}
          currentProfileId={currentProfileId}
          onAttendanceChange={onAttendanceChange}
          onParticipantAction={onParticipantAction}
          canLeave={canLeave}
          isLeaving={isLeaving}
          onLeave={onLeave}
          error={detailsError}
        />
      </aside>
    </section>
  );
}

function GameCard({
  game,
  isSelected,
  action,
  onSelect,
}: {
  game: GameSummary;
  isSelected: boolean;
  action?: ReactNode;
  onSelect: () => void;
}) {
  return (
    <div
      className={cn(
        "cursor-pointer rounded-md border border-border bg-white p-4 shadow-sm transition-all duration-200 ease-out hover:border-primary/60 hover:shadow-md focus:outline-none focus:ring-2 focus:ring-primary",
        isSelected && "border-primary bg-teal-50/35 ring-2 ring-primary/15",
      )}
      role="button"
      tabIndex={0}
      onClick={onSelect}
      onKeyDown={(event) => {
        if (event.key === "Enter" || event.key === " ") {
          event.preventDefault();
          onSelect();
        }
      }}
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <h4 className="font-semibold text-foreground">{game.title}</h4>
          {game.groupName && (
            <p className="mt-1 text-xs font-medium text-primary">{game.groupName}</p>
          )}
          <div className="mt-2 flex flex-wrap gap-x-4 gap-y-2 text-sm text-muted-foreground">
            <span className="inline-flex items-center gap-1.5">
              <MapPin className="size-3.5" aria-hidden="true" />
              {game.location}
            </span>
            <span className="inline-flex items-center gap-1.5">
              <Clock className="size-3.5" aria-hidden="true" />
              {formatDateTime(game.scheduledStartUtc)}
            </span>
          </div>
        </div>
        <div className="flex flex-wrap justify-end gap-2">
          <GameVisibilityBadge visibility={game.visibility} />
          <GameStatusBadge status={game.status} />
        </div>
      </div>
      <PlayerCapacity currentPlayers={game.currentPlayers} maxPlayers={game.maxPlayers} />
      {action && (
        <div
          className="mt-4 flex justify-end"
          onClick={(event) => event.stopPropagation()}
          onKeyDown={(event) => event.stopPropagation()}
        >
          {action}
        </div>
      )}
    </div>
  );
}

function GameDetailsPanel({
  game,
  isLoading,
  isHost,
  isActionPending,
  isJoining,
  onJoin,
  onAction,
  onRequestUnlock,
  onRequestComplete,
  isParticipantActionPending,
  isAttendancePending,
  currentProfileId,
  onAttendanceChange,
  onParticipantAction,
  canLeave,
  isLeaving,
  onLeave,
  error,
}: {
  game: GameDetails | undefined;
  isLoading: boolean;
  isHost: boolean;
  isActionPending: boolean;
  isJoining: boolean;
  onJoin: () => void;
  onAction: (action: "lock" | "start" | "cancel" | "recycle-code") => void;
  onRequestUnlock: () => void;
  onRequestComplete: () => void;
  isParticipantActionPending: boolean;
  isAttendancePending: boolean;
  currentProfileId: string | undefined;
  onAttendanceChange: (status: "Attending" | "NotAttending") => void;
  onParticipantAction: (playerProfileId: string, action: "remove" | "no-show") => void;
  canLeave: boolean;
  isLeaving: boolean;
  onLeave?: () => void;
  error: unknown;
}) {
  if (isLoading) {
    return (
      <div className="flex items-center gap-2 text-sm text-muted-foreground">
        <Loader2 className="size-4 animate-spin" aria-hidden="true" />
        Loading game
      </div>
    );
  }

  if (!game) return <p className="text-sm text-muted-foreground">Select a game to view details.</p>;

  const allowsParticipantChanges = game.status !== "Completed" && game.status !== "Cancelled";
  const allowsLeave = game.status === "Open" || game.status === "Locked";
  const currentParticipant = game.participants.find((participant) => participant.playerProfileId === currentProfileId);
  const canSetAttendance = allowsParticipantChanges && Boolean(currentParticipant);

  return (
    <div className="grid gap-5">
      <div>
        <div className="mb-3 flex items-start justify-between gap-3">
          <h3 className="text-xl font-semibold text-foreground">{game.title}</h3>
          <div className="flex flex-wrap justify-end gap-2">
            <GameVisibilityBadge visibility={game.visibility} />
            <GameStatusBadge status={game.status} />
          </div>
        </div>
        {game.groupName && (
          <p className="mb-2 inline-flex rounded-md bg-teal-50 px-2 py-1 text-xs font-medium text-teal-800">
            Group Game: {game.groupName}
          </p>
        )}
        <p className="text-sm text-muted-foreground">{game.location}</p>
        <p className="mt-1 text-sm text-muted-foreground">{formatDateTime(game.scheduledStartUtc)}</p>
      </div>

      <div className="rounded-md bg-muted p-3">
        <div className="flex flex-wrap items-start justify-between gap-2">
          <div>
            <p className="text-xs font-medium uppercase text-muted-foreground">Join code</p>
            <p className="mt-1 font-mono text-2xl font-semibold tracking-wide text-foreground">{game.joinCode}</p>
          </div>
          {isHost && game.status !== "Completed" && game.status !== "Cancelled" && (
            <Button type="button" variant="outline" disabled={isActionPending} onClick={() => onAction("recycle-code")}>
              <RefreshCw className="size-4" aria-hidden="true" />
              Recycle
            </Button>
          )}
        </div>
      </div>

      {game.result && <FinalScore result={game.result} />}
      {game.notes && (
        <div>
          <h4 className="text-sm font-semibold text-foreground">Notes</h4>
          <p className="mt-1 text-sm leading-6 text-muted-foreground">{game.notes}</p>
        </div>
      )}

      <div>
        <h4 className="text-sm font-semibold text-foreground">
          Players {game.currentPlayers}/{game.maxPlayers}
        </h4>
        <div className="mt-2 grid gap-2">
          {game.participants.map((participant) => (
            <div key={participant.id} className="grid gap-2 rounded-md border border-border px-3 py-2 text-sm">
              <div className="flex items-center justify-between gap-3">
                <div className="min-w-0">
                  <p className="font-medium text-foreground">{participant.displayName}</p>
                  {participant.location && (
                    <p className="text-xs text-muted-foreground">{participant.location}</p>
                  )}
                </div>
                <div className="flex flex-wrap justify-end gap-2">
                  {participant.playerProfileId === game.hostProfileId && <Badge className="bg-white">Host</Badge>}
                  <ParticipantStatusBadge status={participant.status} />
                </div>
              </div>
              {isHost
                && allowsParticipantChanges
                && participant.playerProfileId !== game.hostProfileId
                && ["Joined", "Attending", "NotAttending"].includes(participant.status)
                && (
                <div className="flex flex-wrap justify-end gap-2">
                  <Button
                    type="button"
                    variant="outline"
                    disabled={isParticipantActionPending}
                    onClick={() => onParticipantAction(participant.playerProfileId, "no-show")}
                  >
                    Mark no-show
                  </Button>
                  <Button
                    type="button"
                    variant="outline"
                    disabled={isParticipantActionPending}
                    onClick={() => onParticipantAction(participant.playerProfileId, "remove")}
                  >
                    Remove
                  </Button>
                </div>
              )}
            </div>
          ))}
        </div>
      </div>

      <JoinEligibility game={game} />
      {canSetAttendance && (
        <div className="grid gap-2">
          <p className="text-sm font-semibold text-foreground">Your attendance</p>
          <div className="grid grid-cols-2 gap-2">
            <Button
              type="button"
              variant={currentParticipant?.status === "Attending" ? "default" : "outline"}
              disabled={isAttendancePending}
              onClick={() => onAttendanceChange("Attending")}
            >
              Attending
            </Button>
            <Button
              type="button"
              variant={currentParticipant?.status === "NotAttending" ? "default" : "outline"}
              disabled={isAttendancePending}
              onClick={() => onAttendanceChange("NotAttending")}
            >
              Not attending
            </Button>
          </div>
        </div>
      )}
      {error ? <FieldError message={error} /> : null}
      {game.canJoin && !game.isJoined && !game.isHost && (
        <Button type="button" disabled={isJoining} onClick={onJoin}>
          {isJoining ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <Plus className="size-4" aria-hidden="true" />}
          Join game
        </Button>
      )}
      {isHost && (
        <HostActions
          status={game.status}
          isPending={isActionPending}
          onAction={onAction}
          onRequestUnlock={onRequestUnlock}
          onRequestComplete={onRequestComplete}
        />
      )}
      {canLeave && allowsLeave && game.isJoined && !game.isHost && !game.groupId && (
        <Button type="button" variant="outline" disabled={isLeaving} onClick={onLeave}>
          {isLeaving ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <LogOut className="size-4" aria-hidden="true" />}
          Leave game
        </Button>
      )}
    </div>
  );
}

function HostActions({
  status,
  isPending,
  onAction,
  onRequestUnlock,
  onRequestComplete,
}: {
  status: GameStatus;
  isPending: boolean;
  onAction: (action: "lock" | "start" | "cancel" | "recycle-code") => void;
  onRequestUnlock: () => void;
  onRequestComplete: () => void;
}) {
  if (status === "Completed" || status === "Cancelled") return null;

  return (
    <div className="grid gap-2">
      {status === "Open" && (
        <Button type="button" variant="outline" disabled={isPending} onClick={() => onAction("lock")}>
          <Lock className="size-4" aria-hidden="true" />
          Lock game
        </Button>
      )}
      {status === "Locked" && (
        <Button type="button" variant="outline" disabled={isPending} onClick={onRequestUnlock}>
          <Unlock className="size-4" aria-hidden="true" />
          Unlock game
        </Button>
      )}
      {(status === "Open" || status === "Locked") && (
        <Button type="button" disabled={isPending} onClick={() => onAction("start")}>
          <Play className="size-4" aria-hidden="true" />
          Start game
        </Button>
      )}
      {status === "InProgress" && (
        <Button type="button" disabled={isPending} onClick={onRequestComplete}>
          <CheckCircle2 className="size-4" aria-hidden="true" />
          Complete game
        </Button>
      )}
      <Button type="button" variant="outline" disabled={isPending} onClick={() => onAction("cancel")}>
        {isPending ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <XCircle className="size-4" aria-hidden="true" />}
        Cancel game
      </Button>
    </div>
  );
}

function JoinCodeDialog({
  form,
  isSubmitting,
  error,
  onCancel,
  onSubmit,
}: {
  form: ReturnType<typeof useForm<JoinFormValues>>;
  isSubmitting: boolean;
  error: unknown;
  onCancel: () => void;
  onSubmit: () => void;
}) {
  return (
    <DialogShell>
      <form className="grid gap-4 rounded-md border border-border bg-white p-5 shadow-lg" onSubmit={onSubmit}>
        <div>
          <h3 className="text-lg font-semibold text-foreground">Join by code</h3>
          <p className="mt-1 text-sm text-muted-foreground">Use a public or unlisted game code.</p>
        </div>
        <FieldError message={error} />
        <div className="grid gap-2">
          <Label htmlFor="join-code">Join code</Label>
          <Input id="join-code" className="uppercase" disabled={isSubmitting} {...form.register("joinCode")} />
          <FormError message={form.formState.errors.joinCode?.message} />
        </div>
        <div className="flex flex-wrap justify-end gap-2">
          <Button type="button" variant="outline" disabled={isSubmitting} onClick={onCancel}>
            Cancel
          </Button>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <Search className="size-4" aria-hidden="true" />}
            Join game
          </Button>
        </div>
      </form>
    </DialogShell>
  );
}

function CompleteGameDialog({
  form,
  isSubmitting,
  error,
  onCancel,
  onSubmit,
}: {
  form: ReturnType<typeof useForm<CompleteFormValues>>;
  isSubmitting: boolean;
  error: unknown;
  onCancel: () => void;
  onSubmit: () => void;
}) {
  return (
    <DialogShell>
      <form className="grid gap-4 rounded-md border border-border bg-white p-5 shadow-lg" onSubmit={onSubmit}>
        <div>
          <h3 className="text-lg font-semibold text-foreground">Complete game</h3>
          <p className="mt-1 text-sm text-muted-foreground">Enter the final score. A winner is required.</p>
        </div>
        <FieldError message={error} />
        <div className="grid gap-3 sm:grid-cols-[minmax(0,1fr)_7rem]">
          <div className="grid gap-2">
            <Label htmlFor="team-a-label">Score line</Label>
            <Input id="team-a-label" disabled={isSubmitting} {...form.register("teamALabel")} />
            <FormError message={form.formState.errors.teamALabel?.message} />
          </div>
          <div className="grid gap-2">
            <Label htmlFor="team-a-score">Score</Label>
            <Input id="team-a-score" type="number" min={0} disabled={isSubmitting} {...form.register("teamAScore", { valueAsNumber: true })} />
            <FormError message={form.formState.errors.teamAScore?.message} />
          </div>
        </div>
        <div className="grid gap-3 sm:grid-cols-[minmax(0,1fr)_7rem]">
          <div className="grid gap-2">
            <Label htmlFor="team-b-label">Score line</Label>
            <Input id="team-b-label" disabled={isSubmitting} {...form.register("teamBLabel")} />
            <FormError message={form.formState.errors.teamBLabel?.message} />
          </div>
          <div className="grid gap-2">
            <Label htmlFor="team-b-score">Score</Label>
            <Input id="team-b-score" type="number" min={0} disabled={isSubmitting} {...form.register("teamBScore", { valueAsNumber: true })} />
            <FormError message={form.formState.errors.teamBScore?.message} />
          </div>
        </div>
        <div className="flex flex-wrap justify-end gap-2">
          <Button type="button" variant="outline" disabled={isSubmitting} onClick={onCancel}>
            Cancel
          </Button>
          <Button type="submit" disabled={isSubmitting}>
            {isSubmitting && <Loader2 className="size-4 animate-spin" aria-hidden="true" />}
            Save final score
          </Button>
        </div>
      </form>
    </DialogShell>
  );
}

function ConfirmDialog({
  title,
  body,
  confirmLabel,
  isSubmitting,
  error,
  onCancel,
  onConfirm,
}: {
  title: string;
  body: string;
  confirmLabel: string;
  isSubmitting: boolean;
  error: unknown;
  onCancel: () => void;
  onConfirm: () => void;
}) {
  return (
    <DialogShell>
      <div className="grid gap-4 rounded-md border border-border bg-white p-5 shadow-lg">
        <div>
          <h3 className="text-lg font-semibold text-foreground">{title}</h3>
          <p className="mt-1 text-sm leading-6 text-muted-foreground">{body}</p>
        </div>
        <FieldError message={error} />
        <div className="flex flex-wrap justify-end gap-2">
          <Button type="button" variant="outline" disabled={isSubmitting} onClick={onCancel}>
            Cancel
          </Button>
          <Button type="button" disabled={isSubmitting} onClick={onConfirm}>
            {isSubmitting && <Loader2 className="size-4 animate-spin" aria-hidden="true" />}
            {confirmLabel}
          </Button>
        </div>
      </div>
    </DialogShell>
  );
}

function DialogShell({ children }: { children: ReactNode }) {
  return (
    <div className="fixed inset-0 z-50 grid place-items-center bg-slate-950/40 px-4 py-6">
      <div className="w-full max-w-lg">{children}</div>
    </div>
  );
}

function PlayerCapacity({ currentPlayers, maxPlayers }: { currentPlayers: number; maxPlayers: number }) {
  return (
    <div className="mt-4">
      <div className="mb-1.5 flex items-center justify-between text-xs font-medium text-muted-foreground">
        <span className="inline-flex items-center gap-1.5">
          <Users className="size-3.5" aria-hidden="true" />
          Players
        </span>
        <span>
          {currentPlayers}/{maxPlayers}
        </span>
      </div>
      <div className="h-1.5 overflow-hidden rounded-full bg-muted">
        <div className="h-full rounded-full bg-primary transition-all duration-300 ease-out" style={{ width: `${Math.min(100, (currentPlayers / maxPlayers) * 100)}%` }} />
      </div>
    </div>
  );
}

function FinalScore({ result }: { result: NonNullable<GameDetails["result"]> }) {
  return (
    <div className="rounded-md border border-border bg-white p-3">
      <div className="mb-2 flex items-center gap-2">
        <Trophy className="size-4 text-accent" aria-hidden="true" />
        <h4 className="text-sm font-semibold text-foreground">Final score</h4>
      </div>
      <div className="grid gap-2">
        {result.scoreLines.map((line) => (
          <div key={line.id} className="flex items-center justify-between gap-3 text-sm">
            <span className={cn(line.result === "Win" && "font-semibold text-foreground")}>{line.displayLabel}</span>
            <span className={cn("font-mono text-base", line.result === "Win" && "font-semibold text-foreground")}>{line.score}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

function JoinEligibility({ game }: { game: GameDetails }) {
  const message = game.canJoin
    ? "This game is open for players."
    : game.status === "Open" && game.isFull
      ? "This game is full."
      : "This game is not currently joinable.";

  return <p className="rounded-md bg-muted px-3 py-2 text-sm text-muted-foreground">{message}</p>;
}

function GameStatusBadge({ status }: { status: GameStatus }) {
  const className =
    status === "Open"
      ? "border-teal-200 bg-teal-50 text-teal-800"
      : status === "Locked"
        ? "border-slate-200 bg-slate-50 text-slate-700"
        : status === "InProgress"
          ? "border-blue-200 bg-blue-50 text-blue-800"
          : status === "Completed"
            ? "border-emerald-200 bg-emerald-50 text-emerald-800"
            : "border-red-200 bg-red-50 text-red-800";

  return <Badge className={className}>{status}</Badge>;
}

function GameVisibilityBadge({ visibility }: { visibility: GameVisibility }) {
  const className =
    visibility === "Public"
      ? "border-green-200 bg-green-50 text-green-800"
      : visibility === "Unlisted"
        ? "border-amber-200 bg-amber-50 text-amber-800"
        : "border-zinc-200 bg-zinc-50 text-zinc-800";

  return (
    <Badge className={className}>
      <Eye className="size-3" aria-hidden="true" />
      {visibility}
    </Badge>
  );
}

function ParticipantStatusBadge({ status }: { status: GameParticipantStatus }) {
  const className =
    status === "Joined"
      ? "border-teal-200 bg-teal-50 text-teal-800"
      : status === "Attending"
        ? "border-green-200 bg-green-50 text-green-800"
      : status === "NotAttending"
        ? "border-slate-200 bg-slate-50 text-slate-700"
      : status === "Left"
        ? "border-slate-200 bg-slate-50 text-slate-700"
        : status === "Removed"
          ? "border-red-200 bg-red-50 text-red-800"
          : "border-amber-200 bg-amber-50 text-amber-800";

  return <Badge className={className}>{status}</Badge>;
}

function TextField({ id, label, children }: { id: string; label: string; children: ReactNode }) {
  return (
    <div className="grid gap-2">
      <Label htmlFor={id}>{label}</Label>
      {children}
    </div>
  );
}

function FormError({ message }: { message: string | undefined }) {
  if (!message) return null;
  return <p className="text-sm text-red-700">{message}</p>;
}

function FieldError({ message }: { message: unknown }) {
  if (!message) return null;
  return (
    <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
      {message instanceof Error ? message.message : "Request failed."}
    </p>
  );
}

function formatDateTime(value: string) {
  return new Intl.DateTimeFormat(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(new Date(value));
}
