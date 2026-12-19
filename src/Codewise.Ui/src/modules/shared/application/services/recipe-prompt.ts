/**
 * The recipe prompt is deliberately a single instruction: the plan lives in the
 * recipe itself, so the agent only needs its coordinates.
 */
export const RECIPE_PROMPT_TEMPLATE = "Apply recipe {recipeId}";

/** Builds the copy-paste instruction that asks an agent to execute one recipe plan. */
export function buildRecipePrompt(input: {
  recipeId: string;
  moduleId?: string | null;
}): string {
  const prompt = RECIPE_PROMPT_TEMPLATE.replace("{recipeId}", input.recipeId);
  return input.moduleId ? `${prompt} to module ${input.moduleId}` : prompt;
}
