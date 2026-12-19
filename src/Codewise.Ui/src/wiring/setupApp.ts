import { createElement, lazy } from "react";

import type { WorkspaceApis } from "@/modules/shared/application/abstractions/api/workspace-apis";
import { createWorkspaceStore } from "@/modules/shared/application/stores/workspace-logic";
import { createCoverageStore } from "@/modules/shared/application/stores/coverage-logic";
import type { ArchitectureDesignApis } from "@/modules/software-architecture/application/abstractions/api/architecture-design-apis";
import { InMemoryArchitectureDesignApis } from "@/modules/software-architecture/infrastructure/in-memory-apis/inMemoryArchitectureDesignApis";
import { architectureDesignFixture } from "@/modules/software-architecture/infrastructure/in-memory-apis/fixtures/architecture-design";
import { HttpArchitectureDesignApis } from "@/modules/software-architecture/infrastructure/http-apis/httpArchitectureDesignApis";
import { createArchitectureDesignStore } from "@/modules/software-architecture/application/stores/architecture-design-logic";
import type { DevelopmentApis } from "@/modules/development/application/abstractions/api/development-apis";
import { createDevelopmentStore } from "@/modules/development/application/stores/development-logic";
import { InMemoryDevelopmentApis } from "@/modules/development/infrastructure/in-memory-apis/inMemoryDevelopmentApis";
import { HttpDevelopmentApis } from "@/modules/development/infrastructure/http-apis/httpDevelopmentApis";
import type { RecipeApis } from "@/modules/recipes/application/abstractions/api/recipe-apis";
import { createRecipeDetailStore } from "@/modules/recipes/application/stores/recipe-detail-logic";
import { createRecipesStore } from "@/modules/recipes/application/stores/recipes-logic";
import { InMemoryRecipeApis } from "@/modules/recipes/infrastructure/in-memory-apis/inMemoryRecipeApis";
import { HttpRecipeApis } from "@/modules/recipes/infrastructure/http-apis/httpRecipeApis";
import { AppLayout } from "@/modules/shared/presentation/components/layout/AppLayout";
import { InMemoryWorkspaceApis } from "@/modules/shared/infrastructure/in-memory-apis/inMemoryWorkspaceApis";
import { HttpWorkspaceApis } from "@/modules/shared/infrastructure/http-apis/httpWorkspaceApis";
import { HttpClient } from "@/modules/shared/infrastructure/http/httpClient";
import config from "./config";

const useFixtures = import.meta.env.VITE_USE_FIXTURES === "true";

export async function setupApp() {
  const httpClient = new HttpClient(config.apiUrl);

  const workspaceApis: WorkspaceApis = useFixtures
    ? new InMemoryWorkspaceApis()
    : new HttpWorkspaceApis(httpClient);

  const workspaceStore = createWorkspaceStore(workspaceApis);
  const coverageStore = createCoverageStore(workspaceApis);

  const architectureApis: ArchitectureDesignApis = useFixtures
    ? new InMemoryArchitectureDesignApis()
    : new HttpArchitectureDesignApis(httpClient);

  // One store for every stage that reads or edits the architecture model -
  // architecture design and software design share one cache and refresh path.
  const architectureStore = createArchitectureDesignStore(architectureApis);

  const developmentApis: DevelopmentApis = useFixtures
    ? new InMemoryDevelopmentApis(architectureDesignFixture)
    : new HttpDevelopmentApis(httpClient);
  const developmentStore = createDevelopmentStore(developmentApis);

  const recipeApis: RecipeApis = useFixtures
    ? new InMemoryRecipeApis()
    : new HttpRecipeApis(httpClient);
  const recipesStore = createRecipesStore(recipeApis);
  const recipeDetailStore = createRecipeDetailStore(recipeApis);

  const WorkspaceRoutes = lazy(async () => {
    const module = await import("./modules/workspace/setup-workspace");
    const routes = module.setupWorkspace(workspaceStore);

    return { default: () => routes };
  });

  const WorkspaceAreaRoutes = lazy(async () => {
    const module = await import("./modules/workspace/setup-workspace-area");
    const routes = module.setupWorkspaceArea(workspaceStore, coverageStore);

    return { default: () => routes };
  });

  const AssetsRoutes = lazy(async () => {
    const module = await import("./modules/workspace/setup-assets");
    const routes = module.setupAssets(architectureStore);

    return { default: () => routes };
  });

  const ArchitectureRoutes = lazy(async () => {
    const module = await import(
      "./modules/software-architecture/setup-architecture-design"
    );
    const routes = module.setupArchitectureDesign(architectureStore);

    return { default: () => routes };
  });

  const CatalogRoutes = lazy(async () => {
    const module = await import(
      "./modules/software-architecture/setup-architecture-design"
    );
    const routes = module.setupArchitectureCatalog(architectureStore);

    return { default: () => routes };
  });

  const RecipeRoutes = lazy(async () => {
    const module = await import("./modules/recipes/setup-recipes");
    const routes = module.setupRecipes(recipesStore, recipeDetailStore);

    return { default: () => routes };
  });

  const SoftwareRoutes = lazy(async () => {
    const module = await import(
      "./modules/system-design/setup-software-design"
    );
    const routes = module.setupSoftwareDesign(architectureStore);

    return { default: () => routes };
  });

  const DevelopmentRoutes = lazy(async () => {
    const module = await import("./modules/development/setup-development");
    const routes = module.setupDevelopment(
      architectureStore,
      developmentStore,
    );

    return { default: () => routes };
  });

  const AppLayoutWithWorkspace = () =>
    createElement(AppLayout, { workspaceStore });

  return {
    appLayout: AppLayoutWithWorkspace,
    WorkspaceRoutes,
    WorkspaceAreaRoutes,
    AssetsRoutes,
    ArchitectureRoutes,
    CatalogRoutes,
    SoftwareRoutes,
    DevelopmentRoutes,
    RecipeRoutes,
  };
}

export type AppModules = Awaited<ReturnType<typeof setupApp>>;
