import type { StoreApi } from "zustand/vanilla";
import { useNavigate, useParams } from "react-router-dom";
import { useStore } from "zustand";

import type { ArchitectureDesignStore } from "../../../application/stores/architecture-design-logic";
import { useArchitectureModuleLogic } from "../../hooks/useArchitectureModuleLogic";
import { ModuleDetailTemplate } from "../templates/ModuleDetailTemplate";

export function ModuleDetailPage({
  store,
}: {
  store: StoreApi<ArchitectureDesignStore>;
}) {
  const { moduleId = "" } = useParams();
  const logic = useArchitectureModuleLogic(store, moduleId);
  const deleteModule = useStore(store, (state) => state.deleteModule);
  const navigate = useNavigate();

  const onDelete = async () => {
    if (!window.confirm(`Delete module "${moduleId}"?`)) {
      return;
    }

    if (await deleteModule(moduleId)) {
      navigate("/system");
    }
  };

  return (
    <>
      <div className="mb-2 flex justify-end">
        <button
          type="button"
          onClick={() => void onDelete()}
          className="text-[10.5px] font-semibold text-danger hover:underline"
        >
          Delete module
        </button>
      </div>
      <ModuleDetailTemplate
        moduleId={moduleId}
        module={logic.module}
        boundaries={logic.boundaries}
        catalogBoundaries={logic.catalogBoundaries}
        bindingError={logic.bindingError}
        onBindBoundary={logic.bindBoundary}
        onUnbindBoundary={logic.unbindBoundary}
        onUpdateBoundaryBinding={logic.updateBoundaryBinding}
        loading={logic.loading}
        modelLoaded={logic.modelLoaded}
        errors={logic.errors}
        onRetry={logic.reload}
        creatingLayer={logic.creatingLayer}
        setCreatingLayer={logic.setCreatingLayer}
        savingLayer={logic.savingLayer}
        layerCreationError={logic.layerCreationError}
        onCreateLayer={logic.createLayer}
      />
    </>
  );
}
