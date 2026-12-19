import type { LucideIcon } from "lucide-react";
import {
  Boxes,
  Braces,
  LayoutDashboard,
  Workflow,
} from "lucide-react";

import { ROUTES } from "../constants/ROUTES";

export interface NavigationItem {
  id: string;
  label: string;
  shortLabel: string;
  description: string;
  to: string;
  icon: LucideIcon;
  phase: number;
}

export const NAVIGATION_ITEMS: NavigationItem[] = [
  {
    id: "overview",
    label: "Overview",
    shortLabel: "Overview",
    description: "Workspace dashboard",
    to: ROUTES.OVERVIEW,
    icon: LayoutDashboard,
    phase: 1,
  },
  {
    id: "architecture",
    label: "Architecture",
    shortLabel: "Architecture",
    description: "Standalone architectures: layers, component types and capability types",
    to: ROUTES.ARCHITECTURE,
    icon: Boxes,
    phase: 2,
  },
  {
    id: "software",
    label: "System Design",
    shortLabel: "System",
    description: "Modules and boundaries",
    to: ROUTES.SOFTWARE,
    icon: Workflow,
    phase: 4,
  },
  {
    id: "development",
    label: "Development",
    shortLabel: "Dev",
    description: "Components and capabilities",
    to: ROUTES.DEVELOPMENT,
    icon: Braces,
    phase: 5,
  },
];
