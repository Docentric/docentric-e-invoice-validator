import { useToast } from "@/hooks/use-toast";
import {
  Toast,
  ToastClose,
  ToastDescription,
  ToastProvider,
  ToastTitle,
  ToastViewport,
  type ToastProps,
} from "@/components/ui/toast";
import { CheckCircle, XCircle, AlertCircle, Info } from "lucide-react";

/**
 * Shows the active toast messages, each with an icon for its variant.
 * @returns The toast provider with the toasts and the toast viewport.
 */
export function Toaster() {
  const { toasts } = useToast();

  const getIcon = (variant: ToastProps["variant"]) => {
    switch (variant) {
      case "success":
        return <CheckCircle className="h-5 w-5" />;
      case "destructive":
        return <XCircle className="h-5 w-5" />;
      case "warning":
        return <AlertCircle className="h-5 w-5" />;
      case "info":
        return <Info className="h-5 w-5" />;
      default:
        return null;
    }
  };

  return (
    <ToastProvider>
      {toasts.map(function ({ id, title, description, action, variant, ...props }) {
        const icon = getIcon(variant);
        return (
          <Toast key={id} data-testid="toast" variant={variant} {...props}>
            <div className="flex gap-3 items-start">
              {icon && <div className="shrink-0 mt-0.5">{icon}</div>}
              <div className="grid gap-1 flex-1">
                {title && <ToastTitle>{title}</ToastTitle>}
                {description && <ToastDescription>{description}</ToastDescription>}
              </div>
            </div>
            {action}
            <ToastClose />
          </Toast>
        );
      })}
      <ToastViewport />
    </ToastProvider>
  );
}
