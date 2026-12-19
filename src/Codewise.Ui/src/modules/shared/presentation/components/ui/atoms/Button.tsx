import type { ButtonHTMLAttributes, ReactNode } from "react";

import { cn } from "@/modules/shared/presentation/utils/cn";

export type ButtonVariant =
  | "primary"
  | "secondary"
  | "outline"
  | "ghost"
  | "error";

export type ButtonSize = "xs" | "sm" | "md" | "lg";

const VARIANT_CLASS: Record<ButtonVariant, string> = {
  primary:
    "bg-brand text-[color:var(--cw-accent-ink)] hover:brightness-105 active:brightness-95",
  secondary:
    "border border-line bg-panel-2 text-ink hover:border-brand/40 hover:text-ink",
  outline:
    "border border-line bg-transparent text-muted hover:border-brand/40 hover:text-ink",
  ghost: "bg-transparent text-muted hover:bg-soft hover:text-ink",
  error:
    "border border-danger/30 bg-danger/10 text-danger hover:bg-danger/15",
};

const SIZE_CLASS: Record<ButtonSize, string> = {
  xs: "h-7 gap-1 px-2 text-[10px]",
  sm: "h-8 gap-1.5 px-2.5 text-[11px]",
  md: "h-[34px] gap-1.5 px-3 text-[11.5px]",
  lg: "h-9 gap-2 px-4 text-xs",
};

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant;
  size?: ButtonSize;
  loading?: boolean;
  icon?: ReactNode;
}

export function Button({
  variant = "primary",
  size = "md",
  loading = false,
  icon,
  className,
  children,
  disabled,
  type = "button",
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      className={cn(
        "inline-flex items-center justify-center rounded-lg font-semibold whitespace-nowrap transition disabled:pointer-events-none disabled:opacity-50",
        VARIANT_CLASS[variant],
        SIZE_CLASS[size],
        className,
      )}
      disabled={disabled || loading}
      aria-busy={loading || undefined}
      {...rest}
    >
      {loading ? <span className="loading loading-spinner loading-xs" /> : icon}
      {children}
    </button>
  );
}
