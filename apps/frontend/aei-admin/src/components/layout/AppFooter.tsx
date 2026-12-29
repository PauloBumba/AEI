export function AppFooter() {
  return (
    <div className="layout-footer">
      <div className="layout-footer-content">
        <span>
          &copy; {new Date().getFullYear()} AEI · Angola Election Intelligence.
          Todos os direitos reservados.
        </span>
        <span title="Ambiente administrativo">admin</span>
      </div>
    </div>
  );
}
