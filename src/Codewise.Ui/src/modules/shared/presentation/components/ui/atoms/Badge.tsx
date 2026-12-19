import type { ReactNode } from "react";

import { cn } from "@/modules/shared/presentation/utils/cn";

export type BadgeColor =
  | "primary"
  | "secondary"
  | "accent"
  | "neutral"
  | "ghost"
  | "info"
  | "success"
  | "warning"
  | "error";

export type BadgeVariant = "solid" | "soft" | "outline";

export interface BadgeProps {
  children: ReactNode;
  color?: BadgeColor;
  variant?: BadgeVariant;
  size?: "xs" | "sm" | "md";
  className?: string;
}

const COLOR_CLASS: Record<BadgeColor, string> = {
  primary: "bg-brand-soft text-brand",
  secondary: "bg-violet/10 text-violet",
  accent: "bg-amber/10 text-amber",
  neutral: "bg-soft-2 text-muted",
  ghost: "bg-soft text-dim",
  info: "bg-violet/10 text-violet",
  success: "bg-brand-soft text-brand",
  warning: "bg-amber/10 text-amber",
  error: "bg-danger/10 text-danger",
};

const OUTLINE_CLASS: Record<BadgeColor, string> = {
  primary: "border border-brand/30 text-brand",
  secondary: "border border-violet/30 text-violet",
  accent: "border border-amber/30 text-amber",
  neutral: "border border-line text-muted",
  ghost: "border border-line text-dim",
  info: "border border-violet/30 text-violet",
  success: "border border-brand/30 text-brand",
  warning: "border border-amber/30 text-amber",
  error: "border border-danger/30 text-danger",
};

const SIZE_CLASS = {
  xs: "px-1.5 py-[1px] text-[8.5px]",
  sm: "px-[7px] py-[2px] text-[9px]",
  md: "px-2 py-0.5 text-[10px]",
} as const;

export function Badge({
  children,
  color = "ghost",
  variant = "soft",
  size = "sm",
  className,
}: BadgeProps) {
  return (
    <span
      className={cn(
        "inline-flex items-center gap-1 rounded-[5px] font-semibold whitespace-nowrap",
        SIZE_CLASS[size],
        variant === "outline" ? OUTLINE_CLASS[color] : COLOR_CLASS[color],
        className,
      )}
    >
      {children}
    </span>
  );
}
