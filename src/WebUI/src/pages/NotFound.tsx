/**
 * Page for a URL that matches no route. Links to the start page.
 * @returns The page content.
 */
const NotFound = () => (
  <div className="flex min-h-screen items-center justify-center bg-muted">
    <div className="text-center">
      <h1 className="mb-4 text-4xl font-bold">404</h1>
      <p className="mb-4 text-xl text-muted-foreground">This page does not exist.</p>
      <a href="/" className="text-primary underline hover:text-primary/90">
        Go to the start page
      </a>
    </div>
  </div>
);

export default NotFound;
