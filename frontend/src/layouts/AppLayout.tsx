import { useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '../hooks/useAuth';
import { getAuthorizedNavItems } from '../utils/navigation';

function formatRoleLabel(role: 'Manager' | 'Assistant'): string {
  return role === 'Manager' ? 'Library Manager' : 'Library Assistant';
}

export function AppLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [sidebarOpen, setSidebarOpen] = useState(false);

  if (!user) return null;

  const navItems = getAuthorizedNavItems(user.role);
  const operations = navItems.filter((item) => item.section === 'Operations');
  const administration = navItems.filter((item) => item.section === 'Administration');
  const activeItem = navItems.find((item) => location.pathname.startsWith(item.path));

  const handleLogout = () => {
    logout();
    navigate('/login', { replace: true });
  };

  const closeSidebar = () => setSidebarOpen(false);

  return (
    <div className="app-shell">
      <div
        className={`sidebar-backdrop${sidebarOpen ? ' open' : ''}`}
        aria-hidden="true"
        onClick={closeSidebar}
      />

      <aside className={`sidebar${sidebarOpen ? ' open' : ''}`} aria-label="Primary navigation">
        <div className="sidebar-brand">
          <span className="sidebar-logo" aria-hidden="true">
            HU
          </span>
          <div>
            <div className="sidebar-brand-title">Haramaya ULMS</div>
            <div className="sidebar-brand-sub">Central Library Staff Portal</div>
          </div>
        </div>

        <nav className="sidebar-nav">
          <div>
            <div className="sidebar-section-label">Operations</div>
            <ul className="sidebar-list">
              {operations.map((item) => (
                <li key={item.key}>
                  <NavLink
                    to={item.path}
                    className={({ isActive }) => `sidebar-link${isActive ? ' active' : ''}`}
                    onClick={closeSidebar}
                  >
                    <span>{item.label}</span>
                    {!item.implemented && <span className="sidebar-badge">Soon</span>}
                  </NavLink>
                </li>
              ))}
            </ul>
          </div>

          {administration.length > 0 && (
            <div>
              <div className="sidebar-section-label">Administration</div>
              <ul className="sidebar-list">
                {administration.map((item) => (
                  <li key={item.key}>
                    <NavLink
                      to={item.path}
                      className={({ isActive }) => `sidebar-link${isActive ? ' active' : ''}`}
                      onClick={closeSidebar}
                    >
                      <span>{item.label}</span>
                      {!item.implemented && <span className="sidebar-badge">Soon</span>}
                    </NavLink>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </nav>

        <div className="sidebar-footer">
          <button type="button" className="sidebar-logout" onClick={handleLogout}>
            Log out
          </button>
        </div>
      </aside>

      <div className="app-main">
        <header className="topbar">
          <div className="topbar-left">
            <button
              type="button"
              className="menu-toggle"
              aria-label="Toggle navigation menu"
              aria-expanded={sidebarOpen}
              onClick={() => setSidebarOpen((open) => !open)}
            >
              Menu
            </button>
            <div className="topbar-breadcrumb">
              Workspace &rsaquo; <strong>{activeItem?.label ?? 'Staff Portal'}</strong>
            </div>
          </div>

          <div className="topbar-user">
            <div className="topbar-user-info">
              <div className="topbar-user-name">{user.fullName}</div>
              <div className="topbar-user-meta">{user.username}</div>
            </div>
            <span className={`pill ${user.role === 'Manager' ? 'pill-info' : 'pill-success'}`}>
              {formatRoleLabel(user.role)}
            </span>
          </div>
        </header>

        <main className="page-content">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
