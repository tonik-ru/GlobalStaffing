<script lang="ts">
	export let kind: 'success' | 'warning' | 'error' | 'info';
	export let text: string;
	export let tip: string = '';
	export let className: string = '';
</script>

<div class="bbStatus lh-1 t-6 fs90 text-truncate d-block text-center w100 {kind} {className}" data-tip={tip}>
	{text}
</div>

<style>
	:root {
		--status-success: rgba(0, 175, 0, 0.176);
		--status-success-border: rgba(0, 142, 0, 0.578);
		--status-success-text: rgb(0, 133, 0);
		--status-warning: rgba(255, 255, 0, 0.263);
		--status-warning-border: rgba(183, 143, 0, 0.815);
		--status-warning-text: rgb(202, 158, 0);
		--status-error: rgba(231, 0, 0, 0.194);
		--status-error-border: rgba(255, 0, 0, 0.578);
		--status-error-text: rgba(192, 2, 2, 0.87);
	}
	.bbStatus {
		padding: 3px 6px;
		background: var(--status-success);
		border: 1px solid var(--status-success-border);
		border-radius: var(--border-radius);
		color: var(--status-success-text);
	}

	.bbStatus.warning {
		background: var(--status-warning);
		border: 1px solid var(--status-warning-border);
		color: var(--status-warning-text);
	}

	.bbStatus.error {
		background: var(--status-error);
		border: 1px solid var(--status-error-border);
		color: var(--status-error-text);
	}
</style>
