import { cn } from "@/modules/shared/presentation/utils/cn";

export interface LoadingSpinnerProps {
  size?: "xs" | "sm" | "md" | "lg";
  label?: string;
  className?: string;
}

const SIZE_CLASS = {
  xs: "loading-xs",
  sm: "loading-sm",
  md: "loading-md",
  lg: "loading-lg",
} as const;

export function LoadingSpinner({
  size = "md",
  label = "Loading",
  className,
}: LoadingSpinnerProps) {
  return (
    <span
      role="status"
      aria-label={label}
      className={cn(
        "loading loading-spinner text-brand",
        SIZE_CLASS[size],
        className,
      )}
    />
  );
}

export function LoadingPanel({
  label = "Loading",
  className,
}: {
  label?: string;
  className?: string;
}) {
  return (
    <div
      className={cn(
        "flex min-h-48 flex-col items-center justify-center gap-3 rounded-xl border border-line bg-panel text-dim",
        className,
      )}
    >
      <LoadingSpinner size="lg" label={label} />
      <p className="text-[11px]">{label}…</p>
    </div>
  );
}
