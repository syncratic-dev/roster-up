import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Loader2, Save } from 'lucide-react'
import { useEffect } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Textarea } from '@/components/ui/textarea'
import { getMyProfile, saveMyProfile, type PlayerProfile } from '@/lib/api'

const profileSchema = z.object({
  displayName: z
    .string()
    .trim()
    .min(2, 'Display name must be at least 2 characters.')
    .max(80, 'Display name must be 80 characters or fewer.'),
  location: z
    .string()
    .trim()
    .max(120, 'Location must be 120 characters or fewer.')
    .optional()
    .or(z.literal('')),
  bio: z
    .string()
    .trim()
    .max(500, 'Bio must be 500 characters or fewer.')
    .optional()
    .or(z.literal('')),
})

type ProfileFormValues = z.infer<typeof profileSchema>

const emptyProfile: ProfileFormValues = {
  displayName: '',
  location: '',
  bio: '',
}

export function ProfilePage() {
  const queryClient = useQueryClient()
  const profileQuery = useQuery({
    queryKey: ['profile', 'me'],
    queryFn: getMyProfile,
  })

  const form = useForm<ProfileFormValues>({
    resolver: zodResolver(profileSchema),
    defaultValues: emptyProfile,
  })

  useEffect(() => {
    if (profileQuery.data) {
      form.reset(toFormValues(profileQuery.data))
    }
  }, [form, profileQuery.data])

  const saveMutation = useMutation({
    mutationFn: saveMyProfile,
    onSuccess: (profile) => {
      queryClient.setQueryData(['profile', 'me'], profile)
      form.reset(toFormValues(profile))
    },
  })

  function handleSubmit(values: ProfileFormValues) {
    saveMutation.mutate({
      displayName: values.displayName,
      location: values.location || null,
      bio: values.bio || null,
    })
  }

  const isBusy = profileQuery.isLoading || saveMutation.isPending

  return (
    <section className="max-w-3xl">
      <div className="mb-6">
        <p className="text-sm font-medium text-primary">Player profile</p>
        <h2 className="text-3xl font-semibold text-foreground">Profile</h2>
      </div>

      <form
        className="rounded-md border border-border bg-white p-5"
        onSubmit={form.handleSubmit(handleSubmit)}
      >
        <div className="grid gap-5">
          <div className="grid gap-2">
            <Label htmlFor="displayName">Display name</Label>
            <Input
              id="displayName"
              autoComplete="nickname"
              disabled={isBusy}
              {...form.register('displayName')}
            />
            {form.formState.errors.displayName && (
              <p className="text-sm text-red-700">
                {form.formState.errors.displayName.message}
              </p>
            )}
          </div>

          <div className="grid gap-2">
            <Label htmlFor="location">Location</Label>
            <Input
              id="location"
              autoComplete="address-level2"
              disabled={isBusy}
              placeholder="City or region"
              {...form.register('location')}
            />
            {form.formState.errors.location && (
              <p className="text-sm text-red-700">
                {form.formState.errors.location.message}
              </p>
            )}
          </div>

          <div className="grid gap-2">
            <Label htmlFor="bio">Bio</Label>
            <Textarea
              id="bio"
              disabled={isBusy}
              placeholder="Preferred positions, play style, or availability notes"
              {...form.register('bio')}
            />
            {form.formState.errors.bio && (
              <p className="text-sm text-red-700">
                {form.formState.errors.bio.message}
              </p>
            )}
          </div>

          {profileQuery.error && (
            <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
              Could not load profile.
            </p>
          )}

          {saveMutation.error && (
            <p className="rounded-md border border-red-200 bg-red-50 px-3 py-2 text-sm text-red-700">
              {saveMutation.error instanceof Error
                ? saveMutation.error.message
                : 'Could not save profile.'}
            </p>
          )}

          {saveMutation.isSuccess && !form.formState.isDirty && (
            <p className="rounded-md border border-teal-200 bg-teal-50 px-3 py-2 text-sm text-teal-800">
              Profile saved.
            </p>
          )}

          <div className="flex justify-end">
            <Button type="submit" disabled={isBusy}>
              {isBusy ? (
                <Loader2 className="size-4 animate-spin" aria-hidden="true" />
              ) : (
                <Save className="size-4" aria-hidden="true" />
              )}
              Save profile
            </Button>
          </div>
        </div>
      </form>
    </section>
  )
}

function toFormValues(profile: PlayerProfile): ProfileFormValues {
  return {
    displayName: profile.displayName,
    location: profile.location ?? '',
    bio: profile.bio ?? '',
  }
}
