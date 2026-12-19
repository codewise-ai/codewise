import { Compass } from "lucide-react";
import { useNavigate } from "react-router-dom";

import { Button, EmptyState } from "@/modules/shared/presentation/components/ui";
import { ROUTES } from "../../constants/ROUTES";

export function NotFoundPage() {
  const navigate = useNavigate();

  return (
    <EmptyState
      icon={<Compass aria-hidden="true" className="size-6" />}
      title="Page not found"
      description="This area does not exist. Return to the overview to continue."
      action={
        <Button size="sm" onClick={() => navigate(ROUTES.OVERVIEW)}>
          Back to overview
        </Button>
      }
    />
  );
}
