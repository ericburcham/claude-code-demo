import styles from './Placeholder.module.css';

export default function Accounting() {
  return (
    <div className={styles.placeholder}>
      <div className={styles.icon}>
        <svg viewBox="0 0 64 64" width="64" height="64" fill="none" stroke="currentColor" strokeWidth="1.5">
          <rect x="12" y="8" width="40" height="48" rx="3" />
          <line x1="20" y1="20" x2="44" y2="20" />
          <line x1="20" y1="28" x2="44" y2="28" />
          <line x1="20" y1="36" x2="44" y2="36" />
          <line x1="20" y1="44" x2="36" y2="44" />
          <path d="M38 44h6" strokeWidth="2" opacity="0.5" />
        </svg>
      </div>
      <h2 className={styles.title}>Accounting</h2>
      <p className={styles.subtitle}>Coming Soon</p>
      <p className={styles.description}>
        Revenue accounting and settlement tracking will be added in a future phase.
      </p>
    </div>
  );
}
