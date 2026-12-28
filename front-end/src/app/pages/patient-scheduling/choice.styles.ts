/** Shared by the patient booking and reschedule pages. */
export const choiceStyles = `
  .page {
    display: flex;
    flex-direction: column;
    gap: var(--app-space-4);
    max-width: 720px;
  }
  h2 {
    margin: 0;
    font-size: var(--app-font-body);
    font-weight: 600;
  }
  .contact {
    margin: 0;
    font-weight: 600;
  }
  .contact a {
    display: inline-block;
    min-height: 44px;
    line-height: 44px;
  }
  .progress {
    margin: 0;
    color: var(--app-color-text-muted);
    font-size: var(--app-font-caption);
  }
  .choices {
    display: grid;
    gap: var(--app-space-2);
    margin: 0;
    padding: 0;
    list-style: none;
  }
  .choices button {
    display: flex;
    flex-direction: column;
    gap: 2px;
    width: 100%;
    min-height: 56px;
    padding: var(--app-space-3) var(--app-space-4);
    border-radius: var(--app-radius-lg);
    background: var(--app-color-surface-raised);
    box-shadow: var(--app-shadow-floating);
    color: var(--app-color-text);
    font: inherit;
    text-align: start;
    cursor: pointer;
  }
  .choices button span {
    color: var(--app-color-text-muted);
    font-size: var(--app-font-caption);
  }
  .choices button:focus-visible {
    outline: 2px solid var(--app-color-focus);
    outline-offset: 2px;
  }
  .field {
    display: grid;
    gap: var(--app-space-2);
    margin: 0;
    padding: 0;
    border: 0;
  }
  .field legend {
    padding: 0;
    font-weight: 600;
  }
  .summary {
    display: grid;
    gap: var(--app-space-3);
    margin: 0;
  }
  .summary dt {
    color: var(--app-color-text-muted);
    font-size: var(--app-font-caption);
  }
  .summary dd {
    margin: 0;
    font-weight: 600;
  }
  .actions {
    display: flex;
    flex-wrap: wrap;
    gap: var(--app-space-2);
  }
  .actions ion-button {
    margin: 0;
  }
  @media (width < 576px) {
    .actions ion-button {
      flex: 1 1 100%;
    }
  }
`;
