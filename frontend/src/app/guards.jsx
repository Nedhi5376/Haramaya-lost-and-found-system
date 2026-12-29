import { AccessDenied } from "@/components/ui";
import { ROLE_META } from "@/constants";
import { canAccessPage } from "@/utils/rbac";

/**
 * Renders `children` when the active role is authorized for `page`,
 * otherwise displays the AccessDenied fallback screen.
 */
export function RouteGuard({ roleId, page, onGoHome, children }) {
  if (!canAccessPage(roleId, page)) {
    return (
      <AccessDenied
        roleLabel={ROLE_META[roleId].label}
        pageId={page}
        onGoHome={onGoHome}
      />
    );
  }
  return children;
}
