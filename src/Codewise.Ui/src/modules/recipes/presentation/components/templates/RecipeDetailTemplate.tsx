import { useEffect, useState } from "react";
import {
  ArrowLeft,
  Check,
  Copy,
  FileText,
  Pencil,
  Play,
  Save,
} from "lucide-react";
import { Link } from "react-router-dom";

import type { ApplicationError } from "@/common/model/types/error";
import type { SpecificationDto } from "@/modules/shared/application/model/dtos/specification";
import type { UpdateSpecificationRequest } from "@/modules/shared/application/model/vms/specification";
import {
  Badge,
  Button,
  EmptyState,
  ErrorAlert,
  LoadingPanel,
  PageHeader,
  SectionCard,
  SpecificationEditor,
} from "@/modules/shared/presentation/components/ui";
import type {
  RecipeAction,
  RecipeCapabilityDto,
  RecipeCheckResultDto,
  RecipeComponentDto,
  RecipeDetailsDto,
  RecipePlaceholderValueDto,
  RecipeState,
} from "../../../application/model/dtos/recipe";
import type {
  RecipeUpdateRequest,
  UpdateRecipePlaceholderValueRequest,
} from "../../../application/model/vms/recipe";

export interface RecipeDetailTemplateProps {
  recipeId: string;
  recipe: RecipeDetailsDto | null;
  loading: boolean;
  errors: ApplicationError[] | null;
  saving: boolean;
  saveErrors: ApplicationError[] | null;
  checking: boolean;
  check: RecipeCheckResultDto | null;
  checkErrors: ApplicationError[] | null;
  copied: boolean;
  specification: SpecificationDto | null | undefined;
  specificationLoading: boolean;
  specificationErrors: ApplicationError[] | null;
  specificationSaveErrors: ApplicationError[] | null;
  savingSpecification: boolean;
  onReloadSpecification: () => void;
  onCopyPrompt: () => Promise<void>;
  onSaveRecipe: (input: RecipeUpdateRequest) => Promise<boolean>;
  onSetState: (state: RecipeState) => Promise<boolean>;
  onCheck: () => Promise<void>;
  onSavePlaceholderValue: (
    module: string,
    capabilityTypeId: string,
    capabilityId: string,
    componentId: string,
    placeholderId: string,
    update: UpdateRecipePlaceholderValueRequest,
  ) => Promise<boolean>;
  onSaveSpecification: (
    key: string,
    update: UpdateSpecificationRequest,
  ) => Promise<boolean>;
}

export function RecipeDetailTemplate({
  recipeId,
  recipe,
  loading,
  errors,
  saving,
  saveErrors,
  checking,
  check,
  checkErrors,
  copied,
  specification,
  specificationLoading,
  specificationErrors,
  specificationSaveErrors,
  savingSpecification,
  onReloadSpecification,
  onCopyPrompt,
  onSaveRecipe,
  onSetState,
  onCheck,
  onSavePlaceholderValue,
  onSaveSpecification,
}: RecipeDetailTemplateProps) {
  if (loading && !recipe) {
    return <LoadingPanel label="Reading the recipe" />;
  }

  if (!recipe) {
    return (
      <EmptyState
        title="Recipe not found"
        description={
          errors
            ? "The recipe could not be read. Check the host log and retry."
            : `No recipe with the id "${recipeId}" exists in this workspace.`
        }
        action={
          <Link
            to="/development/recipes"
            className="inline-flex h-8 items-center rounded-lg bg-brand px-2.5 text-[11px] font-semibold text-[color:var(--cw-accent-ink)]"
          >
            Back to Recipes
          </Link>
        }
      />
    );
  }

  const current = recipe;
  const modules = [...new Set(current.capabilities.map((capability) => capability.module))].sort();

  return (
    <div className="space-y-4">
      <PageHeader
        title={current.name}
        description={`${current.capabilities.length} capabilities across ${modules.length} modules - workspace-level change plan.`}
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
            <Link to="/development/recipes" className="hover:text-ink">
              Recipes
            </Link>
            <span>/</span>
            <span className="text-ink">{current.id}</span>
          </>
        }
        actions={
          <>
            <label className="flex h-8 items-center gap-2 text-[10px] font-semibold text-dim">
              State
              <select
                value={current.state}
                onChange={(event) => void onSetState(event.target.value as RecipeState)}
                disabled={saving}
                aria-label="Recipe state"
                className="h-7 rounded-lg border border-line bg-panel-2 px-1.5 text-[10px] text-muted focus:border-brand/60 focus:outline-none"
              >
                <option value="pending">pending</option>
                <option value="in-progress">in-progress</option>
                <option value="done">done</option>
              </select>
            </label>
            <Button
              size="sm"
              variant="secondary"
              icon={
                copied ? (
                  <Check aria-hidden="true" className="size-3.5" />
                ) : (
                  <Copy aria-hidden="true" className="size-3.5" />
                )
              }
              onClick={() => void onCopyPrompt()}
            >
              {copied ? "Copied" : "Copy prompt"}
            </Button>
            <Link
              to="/development/recipes"
              className="inline-flex h-8 items-center gap-1 rounded-lg border border-line px-2.5 text-[10.5px] font-semibold text-muted hover:text-ink"
            >
              <ArrowLeft aria-hidden="true" className="size-3" />
              All recipes
            </Link>
          </>
        }
      />

      {errors ? (
        <ErrorAlert errors={errors} title="Could not load the recipe" />
      ) : null}
      {saveErrors ? (
        <ErrorAlert errors={saveErrors} title="The save was rejected" />
      ) : null}

      <SectionCard
        title="Specification"
        description="The intent and design notes of this change plan; stored through the unified specification mechanism."
      >
        <SpecificationEditor
          document={specification}
          loading={specificationLoading}
          errors={specificationErrors}
          onRetry={onReloadSpecification}
          saving={savingSpecification}
          saveError={specificationSaveErrors}
          onSave={(input) =>
            onSaveSpecification(current.specificationKey, input)
          }
        />
      </SectionCard>

      <PlanSection
        recipe={current}
        saving={saving}
        checking={checking}
        check={check}
        checkErrors={checkErrors}
        onSaveRecipe={onSaveRecipe}
        onCheck={onCheck}
        onSavePlaceholderValue={onSavePlaceholderValue}
      />

      <p className="flex items-center gap-1.5 text-[9.5px] text-dim">
        <FileText aria-hidden="true" className="size-3" />
        Source files are written by the agent; Codewise validates and registers them. The plan
        only references model identities and stored placeholder values.
      </p>
    </div>
  );
}

function PlanSection({
  recipe,
  saving,
  checking,
  check,
  checkErrors,
  onSaveRecipe,
  onCheck,
  onSavePlaceholderValue,
}: {
  recipe: RecipeDetailsDto;
  saving: boolean;
  checking: boolean;
  check: RecipeCheckResultDto | null;
  checkErrors: ApplicationError[] | null;
  onSaveRecipe: (input: RecipeUpdateRequest) => Promise<boolean>;
  onCheck: () => Promise<void>;
  onSavePlaceholderValue: RecipeDetailTemplateProps["onSavePlaceholderValue"];
}) {
  const [editing, setEditing] = useState(false);
  const [draft, setDraft] = useState("");
  const [jsonError, setJsonError] = useState<string | null>(null);

  useEffect(() => {
    if (!editing) {
      setDraft(toPlanJson(recipe));
      setJsonError(null);
    }
  }, [recipe, editing]);

  const toggleEditing = () => {
    if (!editing) {
      setDraft(toPlanJson(recipe));
      setJsonError(null);
    }

    setEditing((value) => !value);
  };

  const submitPlan = async () => {
    let parsed: unknown;
    try {
      parsed = JSON.parse(draft);
    } catch (error) {
      setJsonError(
        error instanceof Error ? `Invalid JSON: ${error.message}` : "Invalid JSON.",
      );
      return;
    }

    if (
      typeof parsed !== "object" ||
      parsed === null ||
      Array.isArray(parsed) ||
      !Array.isArray((parsed as { capabilities?: unknown }).capabilities)
    ) {
      setJsonError("The plan must be a JSON object with a capabilities array.");
      return;
    }

    const saved = await onSaveRecipe(parsed as RecipeUpdateRequest);
    if (saved) {
      setEditing(false);
    }
  };

  return (
    <SectionCard
      title="Plan"
      description={`${recipe.capabilities.length} capabilities. Use Check to compare the plan with the current model.`}
      actions={
        <>
          <Button
            size="xs"
            variant="secondary"
            loading={checking}
            icon={<Play aria-hidden="true" className="size-3" />}
            onClick={() => void onCheck()}
          >
            Check
          </Button>
          <Button
            size="xs"
            variant="ghost"
            icon={
              editing ? (
                <Check aria-hidden="true" className="size-3" />
              ) : (
                <Pencil aria-hidden="true" className="size-3" />
              )
            }
            onClick={toggleEditing}
          >
            {editing ? "Close editor" : "Edit plan JSON"}
          </Button>
        </>
      }
    >
      <div className="space-y-3">
        {checkErrors ? (
          <ErrorAlert errors={checkErrors} title="The check failed" />
        ) : null}
        {check ? <CheckPanel result={check} /> : null}

        {editing ? (
          <div className="space-y-2">
            <label
              htmlFor="recipe-plan-json"
              className="block text-[9.5px] text-dim"
            >
              Recipe plan JSON (name, state, capabilities; placeholderValues keep their stored
              {" "}
              <code className="font-mono">sha256</code> references)
            </label>
            <textarea
              id="recipe-plan-json"
              rows={22}
              value={draft}
              onChange={(event) => setDraft(event.target.value)}
              spellCheck={false}
              className="w-full rounded-lg border border-line bg-panel-2 p-2 font-mono text-[10px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
            />
            {jsonError ? (
              <p className="text-[9.5px] text-danger">{jsonError}</p>
            ) : null}
            <div className="flex flex-wrap gap-2">
              <Button
                size="sm"
                loading={saving}
                icon={<Save aria-hidden="true" className="size-3" />}
                onClick={() => void submitPlan()}
              >
                Save plan
              </Button>
              <Button
                size="sm"
                variant="outline"
                onClick={() => {
                  setDraft(toPlanJson(recipe));
                  setJsonError(null);
                }}
              >
                Reset
              </Button>
            </div>
          </div>
        ) : recipe.capabilities.length === 0 ? (
          <EmptyState
            title="This plan has no capabilities yet"
            description="Edit the plan JSON to add capabilities and their components."
          />
        ) : (
          <div className="space-y-3">
            {recipe.capabilities.map((capability) => (
              <CapabilityCard
                key={`${capability.module}/${capability.capabilityTypeId}/${capability.id}`}
                capability={capability}
                saving={saving}
                onSavePlaceholderValue={onSavePlaceholderValue}
              />
            ))}
          </div>
        )}
      </div>
    </SectionCard>
  );
}

function CapabilityCard({
  capability,
  saving,
  onSavePlaceholderValue,
}: {
  capability: RecipeCapabilityDto;
  saving: boolean;
  onSavePlaceholderValue: RecipeDetailTemplateProps["onSavePlaceholderValue"];
}) {
  return (
    <section className="rounded-xl border border-line bg-panel-2/30">
      <header className="flex flex-wrap items-center gap-2 border-b border-line/60 px-3 py-2">
        <ActionBadge action={capability.action} />
        <strong className="text-[11px] font-semibold text-ink">
          {capability.name}
        </strong>
        <code className="font-mono text-[9px] text-dim">
          {capability.id}
        </code>
        <Badge color="ghost" variant="outline" size="xs">
          {capability.module}
        </Badge>
        <Badge color="ghost" variant="outline" size="xs">
          {capability.capabilityTypeId}
        </Badge>
        <span className="ml-auto text-[9px] text-dim">
          {capability.components.length} components
        </span>
      </header>

      <div className="space-y-2 p-3">
        {capability.components.length === 0 ? (
          <p className="text-[10px] text-dim">No components referenced.</p>
        ) : (
          capability.components.map((component) => (
            <ComponentCard
              key={component.componentId}
              capability={capability}
              component={component}
              saving={saving}
              onSavePlaceholderValue={onSavePlaceholderValue}
            />
          ))
        )}
      </div>
    </section>
  );
}

function ComponentCard({
  capability,
  component,
  saving,
  onSavePlaceholderValue,
}: {
  capability: RecipeCapabilityDto;
  component: RecipeComponentDto;
  saving: boolean;
  onSavePlaceholderValue: RecipeDetailTemplateProps["onSavePlaceholderValue"];
}) {
  return (
    <div className="rounded-lg border border-line/70 bg-panel p-3">
      <header className="flex flex-wrap items-center gap-2">
        <ActionBadge action={component.action} />
        <strong className="text-[10.5px] font-semibold text-ink">
          {component.name}
        </strong>
        <code className="font-mono text-[9px] text-dim">
          {component.componentId}
        </code>
        <Badge color="ghost" variant="outline" size="xs">
          boundary: {component.boundaryId}
        </Badge>
        {component.slotId ? (
          <Badge color="info" variant="soft" size="xs">
            slot: {component.slotId}
          </Badge>
        ) : (
          <Badge color="ghost" variant="outline" size="xs">
            layer: {component.layerId ?? "?"}
          </Badge>
        )}
        {component.componentTypeId ? (
          <Badge color="ghost" variant="outline" size="xs">
            type: {component.componentTypeId}
          </Badge>
        ) : null}
      </header>

      <div className="mt-2 space-y-2">
        {component.placeholderValues.length === 0 ? (
          <p className="text-[9.5px] text-dim">No placeholder values stored for this component.</p>
        ) : (
          component.placeholderValues.map((value) => (
            <PlaceholderValueEditor
              key={value.id}
              value={value}
              saving={saving}
              onSave={(content, expectedSha256) =>
                onSavePlaceholderValue(
                  capability.module,
                  capability.capabilityTypeId,
                  capability.id,
                  component.componentId,
                  value.id,
                  { content, expectedSha256 },
                )
              }
            />
          ))
        )}
      </div>
    </div>
  );
}

function PlaceholderValueEditor({
  value,
  saving,
  onSave,
}: {
  value: RecipePlaceholderValueDto;
  saving: boolean;
  onSave: (
    content: string,
    expectedSha256: string | null,
  ) => Promise<boolean>;
}) {
  const [draft, setDraft] = useState(value.content ?? "");

  useEffect(() => {
    setDraft(value.content ?? "");
  }, [value.content]);

  return (
    <div className="rounded-lg border border-line/70 bg-panel-2/40 p-2">
      <div className="mb-1 flex flex-wrap items-center gap-2">
        <code className="font-mono text-[9.5px] font-semibold text-ink">
          {value.id}
        </code>
        {value.sha256 ? (
          <span
            className="font-mono text-[8px] text-dim"
            title={value.sha256}
          >
            sha-256 {value.sha256.slice(0, 10)}
          </span>
        ) : (
          <Badge color="ghost" variant="outline" size="xs">
            not set
          </Badge>
        )}
        <Button
          size="xs"
          variant="secondary"
          className="ml-auto"
          loading={saving}
          disabled={draft === (value.content ?? "")}
          onClick={() => void onSave(draft, value.sha256)}
        >
          Save value
        </Button>
      </div>
      <textarea
        value={draft}
        onChange={(event) => setDraft(event.target.value)}
        rows={4}
        spellCheck={false}
        className="w-full rounded-lg border border-line bg-panel-2 p-2 font-mono text-[10px] leading-relaxed text-ink focus:border-brand/60 focus:outline-none"
      />
    </div>
  );
}

function CheckPanel({ result }: { result: RecipeCheckResultDto }) {
  return (
    <div className="rounded-xl border border-line bg-panel-2/40 p-3">
      <div className="flex flex-wrap items-center gap-2">
        <strong className="text-[10.5px] font-semibold text-ink">Check result</strong>
        <Badge color={result.isValid ? "success" : "error"} size="xs">
          {result.isValid ? "valid" : `${result.issues.length} issues`}
        </Badge>
        <span className="ml-auto text-[9px] text-dim">
          read-only comparison with the current model
        </span>
      </div>

      {result.issues.length > 0 ? (
        <ul className="mt-2 space-y-1">
          {result.issues.map((issue, index) => (
            <li
              key={`${issue.path}-${index}`}
              className="rounded-lg border border-line/70 bg-panel px-2 py-1.5 text-[9.5px]"
            >
              <code className="mr-1.5 font-mono text-[8.5px] text-dim">
                {issue.path}
              </code>
              <span className={issue.severity === "error" ? "text-danger" : "text-amber"}>
                {issue.message}
              </span>
            </li>
          ))}
        </ul>
      ) : null}

      {result.items.length > 0 ? (
        <div className="mt-2 space-y-1">
          {result.items.map((item, index) => (
            <div
              key={`${item.module}-${item.capabilityId}-${item.componentId ?? "capability"}-${index}`}
              className="flex flex-wrap items-center gap-2 rounded-lg border border-line/60 bg-panel px-2 py-1.5 text-[9.5px] text-muted"
            >
              <ActionBadge action={item.action} />
              <code className="font-mono text-[9px] text-dim">
                {item.module}/{item.capabilityTypeId}/{item.capabilityId}
                {item.componentId ? `/${item.componentId}` : ""}
              </code>
              <Badge color={statusColor(item.status)} variant="outline" size="xs">
                {item.status}
              </Badge>
              <span className="text-[9px] text-dim">{item.message}</span>
            </div>
          ))}
        </div>
      ) : null}
    </div>
  );
}

function ActionBadge({ action }: { action: RecipeAction }) {
  const color =
    action === "add" ? "success" : action === "update" ? "info" : "error";
  return (
    <Badge color={color} variant="soft" size="xs">
      {action}
    </Badge>
  );
}

function statusColor(
  status: string,
): "success" | "error" | "warning" | "info" | "ghost" {
  switch (status) {
    case "create":
      return "success";
    case "exists":
      return "info";
    case "conflict":
    case "invalid":
      return "error";
    case "missing":
      return "warning";
    default:
      return "ghost";
  }
}

function toPlanJson(recipe: RecipeDetailsDto): string {
  return JSON.stringify(
    {
      name: recipe.name === recipe.id ? undefined : recipe.name,
      state: recipe.state,
      capabilities: recipe.capabilities.map((capability) => ({
        module: capability.module,
        action: capability.action,
        id: capability.id,
        name: capability.name === capability.id ? undefined : capability.name,
        capabilityTypeId: capability.capabilityTypeId,
        components: capability.components.map((component) => ({
          action: component.action,
          componentId: component.componentId,
          name:
            component.name === component.componentId ? undefined : component.name,
          boundaryId: component.boundaryId,
          ...(component.slotId ? { slotId: component.slotId } : {}),
          ...(component.layerId ? { layerId: component.layerId } : {}),
          ...(component.componentTypeId
            ? { componentTypeId: component.componentTypeId }
            : {}),
          placeholderValues: component.placeholderValues
            .filter((value) => value.sha256 !== null)
            .map((value) => ({ id: value.id, sha256: value.sha256 })),
        })),
      })),
    },
    null,
    2,
  );
}
