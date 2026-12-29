interface LoadingScreenProps {
  message?: string;
}

export function LoadingScreen({ message = 'Checking your session…' }: LoadingScreenProps) {
  return (
    <div className="loading-screen" role="status" aria-live="polite">
      <div className="spinner" aria-hidden="true" />
      <span>{message}</span>
    </div>
  );
}
