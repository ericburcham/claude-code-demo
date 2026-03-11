import styles from './Placeholder.module.css';

export default function Movements() {
  return (
    <div className={styles.placeholder}>
      <div className={styles.icon}>
        <svg viewBox="0 0 64 64" width="64" height="64" fill="none" stroke="currentColor" strokeWidth="1.5">
          <path d="M8 32h48M8 32l12-8v16L8 32zM56 32l-12-8v16L56 32z" />
          <path d="M20 20h24v24H20z" strokeDasharray="4 3" opacity="0.4" />
          <circle cx="32" cy="32" r="4" fill="currentColor" opacity="0.3" />
        </svg>
      </div>
      <h2 className={styles.title}>Movements</h2>
      <p className={styles.subtitle}>Coming Soon</p>
      <p className={styles.description}>
        Pipeline movement tracking will be built during the live demo.
      </p>
    </div>
  );
}
