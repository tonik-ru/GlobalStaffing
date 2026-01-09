<script lang="ts">
	export let kind: 'success' | 'warning' | 'error' | 'info' | 'default';
	export let text: string = '';
	export let tip: string = '';
	export let className: string = '';
</script>

<div class="bbStatus lh-1 t-6 fs90 b-r block w-full! truncate text-center {kind} {className}" data-tip={tip}>
	{text}
	<slot />
</div>

<style>
	.bbStatus {
		padding: 3px 6px;
		background: var(--status-success);
		border: 1px solid var(--status-success-border);
		color: var(--status-success-text);
	}

	.bbStatus.info {
		background: var(--primary-light);
		border: 1px solid var(--primary-light-border);
		color: var(--bba-primary);
	}

	.bbStatus.default {
		background: transparent;
		border: 1px solid var(--border-color);
		color: var(--text-color);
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
