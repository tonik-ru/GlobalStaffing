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
