import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  CalendarDays,
  Clock,
  LogOut,
  Loader2,
  MapPin,
  Plus,
  RefreshCw,
  Search,
  Shield,
  Ticket,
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
  createGroup,
  createGroupGame,
  getGroup,
  joinGroupByCode,
  leaveGroup,
  listGroups,
  recycleGroupJoinCode,
  removeGroupMember,
  type GameSummary,
  type GroupDetails,
  type GroupSummary,
  type PlayerProfile,
} from "@/lib/api";
import { cn } from "@/lib/utils";

const createGroupSchema = z.object({
  name: z.string().trim().min(3, "Name must be at least 3 characters.").max(100, "Name must be 100 characters or fewer."),
  description: z.string().trim().max(1000, "Description must be 1000 characters or fewer.").optional().or(z.literal("")),
});

const joinGroupSchema = z.object({
  joinCode: z.string().trim().min(6, "Group code must be 6 characters.").max(6, "Group code must be 6 characters."),
});

const groupGameSchema = z.object({
  title: z.string().trim().min(3, "Title must be at least 3 characters.").max(100, "Title must be 100 characters or fewer."),
  location: z.string().trim().min(3, "Location must be at least 3 characters.").max(160, "Location must be 160 characters or fewer."),
  scheduledStartLocal: z.string().min(1, "Start time is required."),
  maxPlayers: z.number().int().min(2, "Use at least 2 players.").max(100, "Use 100 players or fewer."),
  visibility: z.enum(["Unlisted", "Private"]),
  notes: z.string().trim().max(1000, "Notes must be 1000 characters or fewer.").optional().or(z.literal("")),
});

type CreateGroupFormValues = z.infer<typeof createGroupSchema>;
type JoinGroupFormValues = z.infer<typeof joinGroupSchema>;
type GroupGameFormValues = z.infer<typeof groupGameSchema>;

type GroupsPageProps = {
  currentProfile: PlayerProfile | null | undefined;
  onOpenGame: (tab: "hosted" | "joined") => void;
};

const defaultCreateGroupValues: CreateGroupFormValues = {
  name: "",
  description: "",
};

const defaultJoinGroupValues: JoinGroupFormValues = {
  joinCode: "",
};

const defaultGroupGameValues: GroupGameFormValues = {
  title: "",
  location: "",
  scheduledStartLocal: "",
  maxPlayers: 8,
  visibility: "Unlisted",
  notes: "",
};

export function GroupsPage({ currentProfile, onOpenGame }: GroupsPageProps) {
  const queryClient = useQueryClient();
  const [selectedGroupIdOverride, setSelectedGroupIdOverride] = useState<string | null>(null);

  const groupsQuery = useQuery({ queryKey: ["groups"], queryFn: listGroups });
  const groups = useMemo(() => groupsQuery.data ?? [], [groupsQuery.data]);
  const selectedGroupId = selectedGroupIdOverride ?? groups[0]?.id ?? null;
  const selectedGroupQuery = useQuery({
    queryKey: ["groups", selectedGroupId],
    queryFn: () => getGroup(selectedGroupId ?? ""),
    enabled: selectedGroupId !== null,
  });

  const createGroupForm = useForm<CreateGroupFormValues>({
    resolver: zodResolver(createGroupSchema),
    defaultValues: defaultCreateGroupValues,
  });
  const joinGroupForm = useForm<JoinGroupFormValues>({
    resolver: zodResolver(joinGroupSchema),
    defaultValues: defaultJoinGroupValues,
  });
  const groupGameForm = useForm<GroupGameFormValues>({
    resolver: zodResolver(groupGameSchema),
    defaultValues: defaultGroupGameValues,
  });

  const cacheGroup = (group: GroupDetails) => {
    queryClient.invalidateQueries({ queryKey: ["groups"] });
    queryClient.setQueryData(["groups", group.id], group);
    setSelectedGroupIdOverride(group.id);
  };

  const createGroupMutation = useMutation({
    mutationFn: createGroup,
    onSuccess: (group) => {
      cacheGroup(group);
      createGroupForm.reset(defaultCreateGroupValues);
    },
  });

  const joinGroupMutation = useMutation({
    mutationFn: joinGroupByCode,
    onSuccess: (group) => {
      cacheGroup(group);
      joinGroupForm.reset(defaultJoinGroupValues);
    },
  });

  const createGroupGameMutation = useMutation({
    mutationFn: ({
      groupId,
      values,
    }: {
      groupId: string;
      values: GroupGameFormValues;
    }) =>
      createGroupGame(groupId, {
        title: values.title,
        location: values.location,
        scheduledStartUtc: new Date(values.scheduledStartLocal).toISOString(),
        notes: values.notes || null,
        maxPlayers: values.maxPlayers,
        visibility: values.visibility,
      }),
    onSuccess: (_game, variables) => {
      queryClient.invalidateQueries({ queryKey: ["groups"] });
      queryClient.invalidateQueries({ queryKey: ["groups", variables.groupId] });
      queryClient.invalidateQueries({ queryKey: ["games", "hosted"] });
      groupGameForm.reset(defaultGroupGameValues);
    },
  });

  const recycleCodeMutation = useMutation({
    mutationFn: recycleGroupJoinCode,
    onSuccess: cacheGroup,
  });

  const removeMemberMutation = useMutation({
    mutationFn: ({ groupId, playerProfileId }: { groupId: string; playerProfileId: string }) =>
      removeGroupMember(groupId, playerProfileId),
    onSuccess: (group) => {
      cacheGroup(group);
      queryClient.invalidateQueries({ queryKey: ["games"] });
    },
  });

  const leaveGroupMutation = useMutation({
    mutationFn: leaveGroup,
    onSuccess: (_value, groupId) => {
      queryClient.invalidateQueries({ queryKey: ["groups"] });
      queryClient.removeQueries({ queryKey: ["groups", groupId] });
      queryClient.invalidateQueries({ queryKey: ["games"] });
      setSelectedGroupIdOverride(null);
    },
  });

  const selectedGroup = selectedGroupQuery.data;
  const profileMessage = currentProfile ? null : "Create your player profile before creating or joining groups.";

  function handleCreateGroup(values: CreateGroupFormValues) {
    createGroupMutation.mutate({
      name: values.name,
      description: values.description || null,
    });
  }

  function handleJoinGroup(values: JoinGroupFormValues) {
    joinGroupMutation.mutate(values.joinCode);
  }

  function handleCreateGroupGame(values: GroupGameFormValues) {
    if (!selectedGroup) return;
    createGroupGameMutation.mutate({ groupId: selectedGroup.id, values });
  }

  return (
    <div className="grid gap-6">
      {profileMessage && (
        <p className="rounded-md border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-800">{profileMessage}</p>
      )}

      <Tabs defaultValue="groups" className="grid gap-4">
        <TabsList className="w-full justify-start overflow-x-auto sm:w-fit">
          <TabsTrigger value="groups">My Groups</TabsTrigger>
          <TabsTrigger value="create">Create Group</TabsTrigger>
          <TabsTrigger value="join">Join by Code</TabsTrigger>
        </TabsList>

        <TabsContent value="groups">
          <section className="grid gap-5 xl:grid-cols-[minmax(18rem,24rem)_minmax(0,1fr)]">
            <div className="grid gap-3">
              {groupsQuery.isLoading ? (
                <LoadingLine label="Loading groups" />
              ) : groups.length === 0 ? (
                <EmptyPanel message="No groups yet." />
              ) : (
                groups.map((group) => (
                  <GroupCard
                    key={group.id}
                    group={group}
                    isSelected={group.id === selectedGroupId}
                    onSelect={() => setSelectedGroupIdOverride(group.id)}
                  />
                ))
              )}
            </div>

            <GroupDetailsPanel
              group={selectedGroup}
              isLoading={selectedGroupQuery.isLoading}
              error={selectedGroupQuery.error ?? createGroupGameMutation.error ?? recycleCodeMutation.error ?? removeMemberMutation.error ?? leaveGroupMutation.error}
              form={groupGameForm}
              currentProfile={currentProfile}
              isCreatingGame={createGroupGameMutation.isPending}
              isRecyclingCode={recycleCodeMutation.isPending}
              isRemovingMember={removeMemberMutation.isPending}
              isLeavingGroup={leaveGroupMutation.isPending}
              onCreateGame={groupGameForm.handleSubmit(handleCreateGroupGame)}
              onRecycleCode={(groupId) => recycleCodeMutation.mutate(groupId)}
              onRemoveMember={(groupId, playerProfileId) => removeMemberMutation.mutate({ groupId, playerProfileId })}
              onLeaveGroup={(groupId) => leaveGroupMutation.mutate(groupId)}
              onOpenGame={onOpenGame}
            />
          </section>
        </TabsContent>

        <TabsContent value="create">
          <form className="max-w-2xl rounded-md border border-border bg-white p-5" onSubmit={createGroupForm.handleSubmit(handleCreateGroup)}>
            <PanelTitle icon={<Users className="size-5 text-primary" aria-hidden="true" />} title="Create private group" />
            <div className="grid gap-4">
              <FieldError message={createGroupMutation.error} />
              <TextField id="group-name" label="Name">
                <Input id="group-name" disabled={!currentProfile || createGroupMutation.isPending} {...createGroupForm.register("name")} />
                <FormError message={createGroupForm.formState.errors.name?.message} />
              </TextField>
              <TextField id="group-description" label="Description">
                <Textarea id="group-description" disabled={!currentProfile || createGroupMutation.isPending} {...createGroupForm.register("description")} />
                <FormError message={createGroupForm.formState.errors.description?.message} />
              </TextField>
              <Button type="submit" disabled={!currentProfile || createGroupMutation.isPending}>
                {createGroupMutation.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <Plus className="size-4" aria-hidden="true" />}
                Create group
              </Button>
            </div>
          </form>
        </TabsContent>

        <TabsContent value="join">
          <form className="max-w-2xl rounded-md border border-border bg-white p-5" onSubmit={joinGroupForm.handleSubmit(handleJoinGroup)}>
            <PanelTitle icon={<Ticket className="size-5 text-primary" aria-hidden="true" />} title="Join group by code" />
            <div className="grid gap-4">
              <FieldError message={joinGroupMutation.error} />
              <TextField id="group-code" label="Group code">
                <Input id="group-code" className="uppercase" disabled={!currentProfile || joinGroupMutation.isPending} {...joinGroupForm.register("joinCode")} />
                <FormError message={joinGroupForm.formState.errors.joinCode?.message} />
              </TextField>
              <Button type="submit" disabled={!currentProfile || joinGroupMutation.isPending}>
                {joinGroupMutation.isPending ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <Search className="size-4" aria-hidden="true" />}
                Join group
              </Button>
            </div>
          </form>
        </TabsContent>
      </Tabs>
    </div>
  );
}

function GroupCard({
  group,
  isSelected,
  onSelect,
}: {
  group: GroupSummary;
  isSelected: boolean;
  onSelect: () => void;
}) {
  return (
    <button
      type="button"
      onClick={onSelect}
      className={cn(
        "rounded-md border border-border bg-white p-4 text-left shadow-sm transition-all hover:border-primary/60 hover:shadow-md focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary",
        isSelected && "border-primary bg-teal-50/35 ring-2 ring-primary/15",
      )}
    >
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <h3 className="font-semibold text-foreground">{group.name}</h3>
          <p className="mt-1 text-sm text-muted-foreground">{group.memberCount} members</p>
        </div>
        <RoleBadge role={group.currentUserRole} />
      </div>
      <p className="mt-3 font-mono text-sm text-foreground">{group.joinCode}</p>
    </button>
  );
}

function GroupDetailsPanel({
  group,
  isLoading,
  error,
  form,
  currentProfile,
  isCreatingGame,
  isRecyclingCode,
  isRemovingMember,
  isLeavingGroup,
  onCreateGame,
  onRecycleCode,
  onRemoveMember,
  onLeaveGroup,
  onOpenGame,
}: {
  group: GroupDetails | undefined;
  isLoading: boolean;
  error: unknown;
  form: ReturnType<typeof useForm<GroupGameFormValues>>;
  currentProfile: PlayerProfile | null | undefined;
  isCreatingGame: boolean;
  isRecyclingCode: boolean;
  isRemovingMember: boolean;
  isLeavingGroup: boolean;
  onCreateGame: () => void;
  onRecycleCode: (groupId: string) => void;
  onRemoveMember: (groupId: string, playerProfileId: string) => void;
  onLeaveGroup: (groupId: string) => void;
  onOpenGame: (tab: "hosted" | "joined") => void;
}) {
  if (isLoading) return <LoadingLine label="Loading group" />;
  if (!group) return <EmptyPanel message="Select a group to view details." />;

  const isOwner = group.currentUserRole === "Owner";

  return (
    <section className="grid gap-5">
      <div className="rounded-md border border-border bg-white p-5">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="text-2xl font-semibold text-foreground">{group.name}</h2>
              <RoleBadge role={group.currentUserRole} />
            </div>
            {group.description && <p className="mt-2 text-sm leading-6 text-muted-foreground">{group.description}</p>}
          </div>
          <div className="rounded-md bg-muted px-3 py-2 text-right">
            <p className="text-xs font-medium uppercase text-muted-foreground">Group code</p>
            <p className="mt-1 font-mono text-lg font-semibold text-foreground">{group.joinCode}</p>
          </div>
        </div>
        <div className="mt-4 flex flex-wrap gap-2">
          {isOwner ? (
            <Button type="button" variant="outline" disabled={isRecyclingCode} onClick={() => onRecycleCode(group.id)}>
              {isRecyclingCode ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <RefreshCw className="size-4" aria-hidden="true" />}
              Recycle code
            </Button>
          ) : (
            <Button type="button" variant="outline" disabled={isLeavingGroup} onClick={() => onLeaveGroup(group.id)}>
              {isLeavingGroup ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <LogOut className="size-4" aria-hidden="true" />}
              Leave group
            </Button>
          )}
        </div>
      </div>

      <div className="grid gap-5 lg:grid-cols-2">
        <div className="rounded-md border border-border bg-white p-5">
          <PanelTitle icon={<Users className="size-5 text-primary" aria-hidden="true" />} title="Members" />
          <div className="grid gap-2">
            {group.members.map((member) => (
              <div key={member.id} className="flex items-center justify-between gap-3 rounded-md border border-border px-3 py-2 text-sm">
                <div className="min-w-0">
                  <p className="font-medium text-foreground">{member.displayName}</p>
                  {member.location && <p className="text-xs text-muted-foreground">{member.location}</p>}
                </div>
                <div className="flex flex-wrap items-center justify-end gap-2">
                  <RoleBadge role={member.role} />
                  {isOwner && member.role !== "Owner" && (
                    <Button
                      type="button"
                      variant="outline"
                      className="h-8 px-2 text-xs"
                      disabled={isRemovingMember}
                      onClick={() => onRemoveMember(group.id, member.playerProfileId)}
                    >
                      <XCircle className="size-3.5" aria-hidden="true" />
                      Remove
                    </Button>
                  )}
                </div>
              </div>
            ))}
          </div>
        </div>

        <div className="rounded-md border border-border bg-white p-5">
          <PanelTitle icon={<CalendarDays className="size-5 text-primary" aria-hidden="true" />} title="Group Games" />
          <div className="grid gap-3">
            {group.games.length === 0 ? (
              <p className="text-sm text-muted-foreground">No group games yet.</p>
            ) : (
              group.games.map((game) => (
                <GroupGameCard
                  key={game.id}
                  game={game}
                  onOpenGame={() => onOpenGame(isOwner ? "hosted" : "joined")}
                />
              ))
            )}
          </div>
        </div>
      </div>

      {isOwner && (
        <form className="rounded-md border border-border bg-white p-5" onSubmit={onCreateGame}>
          <PanelTitle icon={<Plus className="size-5 text-primary" aria-hidden="true" />} title="Create group session" />
          <div className="grid gap-4">
            <FieldError message={error} />
            <TextField id="group-game-title" label="Title">
              <Input id="group-game-title" disabled={!currentProfile || isCreatingGame} {...form.register("title")} />
              <FormError message={form.formState.errors.title?.message} />
            </TextField>
            <TextField id="group-game-location" label="Location">
              <Input id="group-game-location" disabled={!currentProfile || isCreatingGame} {...form.register("location")} />
              <FormError message={form.formState.errors.location?.message} />
            </TextField>
            <div className="grid gap-4 sm:grid-cols-2">
              <TextField id="group-game-start" label="Start">
                <Input id="group-game-start" type="datetime-local" disabled={!currentProfile || isCreatingGame} {...form.register("scheduledStartLocal")} />
                <FormError message={form.formState.errors.scheduledStartLocal?.message} />
              </TextField>
              <TextField id="group-game-max" label="Max players">
                <Input id="group-game-max" type="number" min={2} max={100} disabled={!currentProfile || isCreatingGame} {...form.register("maxPlayers", { valueAsNumber: true })} />
                <FormError message={form.formState.errors.maxPlayers?.message} />
              </TextField>
            </div>
            <div className="grid gap-2">
              <Label htmlFor="group-game-visibility">Visibility</Label>
              <select
                id="group-game-visibility"
                className="h-11 rounded-md border border-border bg-white px-3 text-sm outline-none transition-colors focus:border-primary focus:ring-2 focus:ring-primary/20"
                disabled={!currentProfile || isCreatingGame}
                {...form.register("visibility")}
              >
                <option value="Unlisted">Unlisted - group session with optional drop-ins by game code</option>
                <option value="Private">Private - group/current participants only</option>
              </select>
              <FormError message={form.formState.errors.visibility?.message} />
            </div>
            <TextField id="group-game-notes" label="Description">
              <Textarea id="group-game-notes" disabled={!currentProfile || isCreatingGame} {...form.register("notes")} />
              <FormError message={form.formState.errors.notes?.message} />
            </TextField>
            <Button type="submit" disabled={!currentProfile || isCreatingGame}>
              {isCreatingGame ? <Loader2 className="size-4 animate-spin" aria-hidden="true" /> : <CalendarDays className="size-4" aria-hidden="true" />}
              Create group game
            </Button>
          </div>
        </form>
      )}
    </section>
  );
}

function GroupGameCard({ game, onOpenGame }: { game: GameSummary; onOpenGame: () => void }) {
  return (
    <div className="rounded-md border border-border p-3">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <h4 className="font-semibold text-foreground">{game.title}</h4>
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
        <Badge className="border-amber-200 bg-amber-50 text-amber-800">{game.visibility}</Badge>
      </div>
      <div className="mt-3 flex items-center justify-between gap-3">
        <p className="text-sm text-muted-foreground">
          {game.currentPlayers}/{game.maxPlayers} joined
        </p>
        <Button type="button" variant="outline" onClick={onOpenGame}>
          Open games
        </Button>
      </div>
    </div>
  );
}

function RoleBadge({ role }: { role: "Owner" | "Member" }) {
  return (
    <Badge className={role === "Owner" ? "border-teal-200 bg-teal-50 text-teal-800" : "border-slate-200 bg-slate-50 text-slate-700"}>
      {role === "Owner" && <Shield className="size-3" aria-hidden="true" />}
      {role}
    </Badge>
  );
}

function PanelTitle({ icon, title }: { icon: ReactNode; title: string }) {
  return (
    <div className="mb-4 flex items-center gap-2">
      {icon}
      <h3 className="text-lg font-semibold text-foreground">{title}</h3>
    </div>
  );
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

function LoadingLine({ label }: { label: string }) {
  return (
    <div className="flex items-center gap-2 text-sm text-muted-foreground">
      <Loader2 className="size-4 animate-spin" aria-hidden="true" />
      {label}
    </div>
  );
}

function EmptyPanel({ message }: { message: string }) {
  return (
    <div className="rounded-md border border-border bg-white p-5 text-sm text-muted-foreground">
      {message}
    </div>
  );
}

function formatDateTime(value: string) {
  return new Intl.DateTimeFormat(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  }).format(new Date(value));
}
