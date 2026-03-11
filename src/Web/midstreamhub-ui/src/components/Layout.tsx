import { NavLink, Outlet } from 'react-router-dom';
import styles from './Layout.module.css';

const navItems = [
  { to: '/', label: 'Dashboard', icon: '◈' },
  { to: '/contracts', label: 'Contracts', icon: '◆' },
  { to: '/nominations', label: 'Nominations', icon: '▶' },
  { to: '/movements', label: 'Movements', icon: '◇' },
  { to: '/accounting', label: 'Accounting', icon: '▣' },
];

export default function Layout() {
  return (
    <div className={styles.layout}>
      <aside className={styles.sidebar}>
        <div className={styles.brand}>
          <div className={styles.brandIcon}>
            <svg viewBox="0 0 32 32" width="28" height="28" fill="none">
              <path d="M4 16h6l3-8 4 16 3-12 2 4h6" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round"/>
              <circle cx="16" cy="16" r="14" stroke="currentColor" strokeWidth="1.5" opacity="0.3"/>
            </svg>
          </div>
          <div className={styles.brandText}>
            <span className={styles.brandName}>MidstreamHub</span>
            <span className={styles.brandSub}>NGL Operations</span>
          </div>
        </div>

        <nav className={styles.nav}>
          {navItems.map(item => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              className={({ isActive }) =>
                `${styles.navItem} ${isActive ? styles.navItemActive : ''}`
              }
            >
              <span className={styles.navIcon}>{item.icon}</span>
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>

        <div className={styles.sidebarFooter}>
          <div className={styles.statusDot} />
          <span className={styles.statusText}>System Online</span>
        </div>
      </aside>

      <main className={styles.main}>
        <Outlet />
      </main>
    </div>
  );
}
