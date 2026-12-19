import { useState } from "react";
import { ChevronRight, Layers, Plus, Search } from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import {
  Badge,
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  SearchForm,
  SectionCard,
} from "@/modules/shared/presentation/components/ui";
import type {
  RecipeState,
  RecipeSummaryDto,
} from "../../../application/model/dtos/recipe";

export interface RecipesTemplateProps {
  recipes: RecipeSummaryDto[];
  searchTerm: string;
  onSearch: (value: string) => void;
  onClearSearch: () => void;
  loading: boolean;
  errors: ApplicationError[] | null;
  creating: boolean;
  createErrors: ApplicationError[] | null;
  onCreate: (recipeId: string) => Promise<void>;
}

export function stateColor(state: RecipeState): "neutral" | "warning" | "success" {
  if (state === "done") {
    return "success";
  }

  return state === "in-progress" ? "warning" : "neutral";
}

export function RecipesTemplate({
  recipes,
  searchTerm,
  onSearch,
  onClearSearch,
  loading,
  errors,
  creating,
  createErrors,
  onCreate,
}: RecipesTemplateProps) {
  const [newId, setNewId] = useState("");

  return (
    <div className="space-y-4">
      <PageHeader
        title="Recipes"
        description="Workspace-level change plans: capabilities and components across modules. A recipe stores intent and placeholder values, never source code."
        breadcrumbs={
          <>
            <Link to="/" className="hover:text-ink">
              Overview
            </Link>
            <span>/</span>
            <Link to="/development" className="hover:text-ink">
              Development
            </Link>
            <span>/</span>
            <span className="text-ink">Recipes</span>
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load recipes" />
      ) : null}
      {createErrors ? (
        <ErrorAlert errors={createErrors} title="Could not create the recipe" />
      ) : null}

      <SectionCard
        title="Create a recipe"
        description="The id becomes the recipe file name; the plan is stored in the workspace."
      >
        <div className="flex flex-wrap items-end gap-2">
          <label className="block min-w-[220px] flex-1 text-[9.5px] text-dim">
            Recipe id
            <input
              value={newId}
              onChange={(event) => setNewId(event.target.value)}
              placeholder="user-authentication"
              className="mt-1 h-8 w-full rounded-lg border border-line bg-panel-2 px-2 font-mono text-[11px] text-ink focus:border-brand/60 focus:outline-none"
            />
          </label>
          <Button
            size="sm"
            loading={creating}
            disabled={!newId.trim()}
            icon={<Plus aria-hidden="true" className="size-3.5" />}
            onClick={() => {
              const value = newId;
              setNewId("");
              void onCreate(value);
            }}
          >
            New recipe
          </Button>
        </div>
      </SectionCard>

      <SectionCard bodyClassName="p-0">
        <div className="border-b border-line bg-soft p-2.5">
          <SearchForm
            searchTerm={searchTerm}
            onSubmit={onSearch}
            placeholder="Search recipes, capabilities or modules."
            showSubmitButton={false}
            showClearButton
            onClear={onClearSearch}
          />
        </div>

        {loading ? (
          <LoadingPanel label="Reading recipes" className="min-h-40" />
        ) : recipes.length === 0 ? (
          <EmptyState
            title="No recipes yet"
            description="Create a recipe id above; its plan is stored as recipes/{id}.json in the workspace data directory."
          />
        ) : (
          <div>
            {recipes.map((recipe) => (
              <Link
                key={recipe.id}
                to={`/development/recipes/${encodeURIComponent(recipe.id)}`}
                className="flex items-center gap-3 border-t border-line/60 px-2.5 py-3 transition hover:bg-soft-2"
              >
                <span className="grid size-8 shrink-0 place-items-center rounded-lg bg-brand-soft text-brand">
                  <Layers aria-hidden="true" className="size-4" />
                </span>
                <span className="min-w-0 flex-1">
                  <strong className="block truncate text-[11.5px] font-semibold">
                    {recipe.name}
                  </strong>
                  <small className="mt-0.5 block truncate text-[9.5px] text-dim">
                    {recipe.id}
                  </small>
                  <span className="mt-1 flex flex-wrap gap-1">
                    {recipe.modules.map((module) => (
                      <Badge key={module} color="ghost" variant="outline" size="xs">
                        {module}
                      </Badge>
                    ))}
                  </span>
                </span>
                <span className="hidden text-right md:block">
                  <span className="block text-[10px] font-semibold text-muted">
                    {recipe.capabilityCount} capabilities - {recipe.componentCount} components
                  </span>
                </span>
                <Badge color={stateColor(recipe.state)} size="xs">
                  {recipe.state}
                </Badge>
                <ChevronRight
                  aria-hidden="true"
                  className="size-3.5 shrink-0 text-dim"
                />
              </Link>
            ))}
          </div>
        )}
      </SectionCard>

      <p className="flex items-center gap-1.5 text-[9.5px] text-dim">
        <Search aria-hidden="true" className="size-3" />
        Recipes are workspace-level change plans, opened from Development.
      </p>
    </div>
  );
}
