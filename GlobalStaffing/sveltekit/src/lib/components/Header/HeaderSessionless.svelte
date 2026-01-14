<script lang="ts">
	import { themeID, themeData } from '$lib/services/utilities/stores';
	import { device, contentTheme } from '$lib/services/utilities/general';
	import { goto } from '$app/navigation';
	import Button from '$lib/components/elements/Button.svelte';

	const handleLogin = async () => {
		await goto('/login', { invalidateAll: true });
		window.location.reload();
	};
</script>

<div id="bbHeader" class="wide bg-blur-gray safe-area-top flex w-full!">
	<header class="flex w-full! flex-1 items-center justify-between px-4 pe-0!">
		<a href="/" class="flex items-center" data-sveltekit-preload-data="tap">
			<img class="bbLogo c-p" height="25" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt={$themeData.domain.name} style="min-width:20px;" />
		</a>
		<Button kind="transparent" size="xs" onClick={handleLogin} icon="outline/login-2" className="t-6 h-full! br-0 btn-w2" iconClass="me-1!">Login</Button>
	</header>
</div>

<style>
	#bbHeader {
		min-height: 45px;
		z-index: 3;
		border-bottom: 1px solid var(--border-color);
		width: 100%;
	}

	@media only screen and (max-width: 992px) {
		#bbHeader {
			min-height: 4rem;
		}
		#bbHeader header {
			min-height: 0;
		}
	}
</style>
