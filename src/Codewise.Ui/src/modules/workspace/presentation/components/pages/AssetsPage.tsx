import type { StoreApi } from "zustand/vanilla";

import type { ArchitectureDesignStore } from "@/modules/software-architecture";
import { useAssetsLogic } from "../../hooks/useAssetsLogic";
import { AssetsTemplate } from "../templates/AssetsTemplate";

export function AssetsPage({
  architectureStore,
}: {
  architectureStore: StoreApi<ArchitectureDesignStore>;
}) {
  const logic = useAssetsLogic(architectureStore);

  return (
    <AssetsTemplate
      items={logic.items}
      selected={logic.selected}
      onSelect={logic.selectItem}
      tab={logic.tab}
      onTabChange={logic.setTab}
      specification={logic.specification}
      specificationLoading={logic.specificationLoading}
      specificationError={logic.specificationError}
      specificationSaveError={logic.specificationSaveError}
      savingSpecification={logic.savingSpecification}
      saveSpecification={logic.saveSpecification}
      details={logic.details}
      component={logic.component}
      pathTemplate={logic.pathTemplate}
      contentTemplate={logic.contentTemplate}
      sample={logic.sample}
      templatesLoading={logic.templatesLoading}
      templateError={logic.templateError}
      sampleLoading={logic.sampleLoading}
      sampleError={logic.sampleError}
      loading={logic.loading}
      modelLoaded={logic.modelLoaded}
      errors={logic.errors}
    />
  );
}
