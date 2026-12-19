import { Moon, Sun } from "lucide-react";

import { useTheme } from "@/modules/shared/presentation/theme/ThemeProvider";

export function ThemeToggle() {
  const { theme, toggleTheme } = useTheme();
  const isDark = theme === "dark";
  const label = isDark ? "Switch to light theme" : "Switch to dark theme";

  return (
    <button
      type="button"
      className="grid size-[30px] place-items-center rounded-lg border border-line text-muted transition hover:border-brand/40 hover:text-ink"
      onClick={toggleTheme}
      aria-label={label}
      title={label}
    >
      {isDark ? (
        <Sun aria-hidden="true" className="size-[14px]" />
      ) : (
        <Moon aria-hidden="true" className="size-[14px]" />
      )}
    </button>
  );
}
