<script>
	export let color = 'currentColor';
</script>

<span class="dots">
	<span style="--color: {color}">.</span>
	<span style="--color: {color}">.</span>
	<span style="--color: {color}">.</span>
</span>

<style>
	.dots {
		display: inline-flex;
		gap: 1px;
	}
	.dots span {
		color: var(--color);
		animation: wave 1.5s infinite ease-in-out;
		display: inline-block;
	}
	.dots span:nth-child(2) {
		animation-delay: 0.2s;
	}
	.dots span:nth-child(3) {
		animation-delay: 0.4s;
	}
	@keyframes wave {
		0%,
		100% {
			transform: translateY(0);
		}
		50% {
			transform: translateY(-4px);
		}
	}
</style>
