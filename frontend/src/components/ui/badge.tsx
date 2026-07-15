import * as React from 'react'
import { cn } from '@/lib/utils'

type BadgeProps = React.HTMLAttributes<HTMLSpanElement>

export function Badge({ className, ...props }: BadgeProps) {
  return (
    <span
      className={cn(
        'inline-flex h-6 items-center rounded-md border border-border bg-muted px-2 text-xs font-medium text-foreground',
        className,
      )}
      {...props}
    />
  )
}
