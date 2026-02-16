<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, Input, Label } from '$lib/services/elements';
	import { goto } from '$app/navigation';
	import { LoginInterface } from '../services';
	import type { Login } from '../services';
	import { isSafe, assets } from '$lib/services/utilities/general';
	import { onMount } from 'svelte';

	export let core: Login;

	const handleCancel = async () => {
		await core.resetLoginScreen();
		goto('/login');
	};

	let isMounted = false;
	let showManual2FA = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="_2faCreate ac-c bg-blur b-r ss flex flex-col items-center p-4" style="max-width:700px;">
		<div class="w-full! pb-4 text-center">
			<h5 class="db mb-3 text-center">Two-Factor Authentication</h5>
			<p class="fs90 maxW70 AlignCenter mmaxW100 mb-0 text-center">
				Your accounts needs a 2FA protection in order to login. Please scan the QR code generated, or enter key manually into your Google Authenticator application.
			</p>
		</div>
		<hr class="w-full! m0 p0" />
		<div class="w-full!">
			<div class="row g-3 pt-4">
				<!-- <div class="col-12 col-lg-4 text-center br-1">
					<Label text="Step 1" className="mb-1 AlignCenter" />
					<h6 class="db w-full! mb-3">Use Authenticator App</h6>

					<span class="db w-full! mb-3 fs90">We recommend using Google Authenticator</span>
					<div class="dt wa AlignCenter">
						<Link className="fl cl me-1" href="https://apps.apple.com/us/app/google-authenticator/id388497605" target="_new">
							<img width="80" src="{assets}/content/images/apple-store.svg" alt="Google Authenticator App - Apple Store" />
						</Link>
						<Link className="fl cr" href="https://play.google.com/store/apps/details?id=com.google.android.apps.authenticator2&hl=sl&gl=US" target="_new">
							<img width="90" src="{assets}/content/images/googe-play.svg" alt="Google Authenticator App - Google Play" />
						</Link>
					</div>
				</div> -->
				<div class="col-lg-6 col-12 text-center">
					<Label text="Step 1" className="mb-1 AlignCenter" />
					<h6 class="db w-full!">Scan this QR code</h6>
					{#if isSafe(() => $LoginInterface.objects.loginObj.data.url)}
						<img class="w60 AlignCenter" src={$LoginInterface.objects.loginObj.data.url} alt="Authenticator QR Code" />
					{/if}

					{#if showManual2FA && $LoginInterface.objects?.loginObj?.data?.entryKey}
						<span class="fs100 db t-6 mt-1 mb-2">Enter the code manually:</span>
						<div class="flex items-center justify-center gap-2">
							<!-- <Input value={$LoginInterface.objects.loginObj.data.entryKey} componentClass="round text-center t-6" selectAll readOnly /> -->
							<span class="t-6 fs80 nowrap" style="user-select:all !important;">{$LoginInterface.objects.loginObj.data.entryKey}</span>
							<Button icon="clipboard" size="sm" kind="default" clipboard={$LoginInterface.objects.loginObj.data.entryKey} />
						</div>
					{:else}
						<Link text="Can't scan?" className="AlignCenter dib" onClick={() => (showManual2FA = true)} />
					{/if}
				</div>
				<div class="_2faEnterNew col-lg-6 col-12 px-3 text-center">
					<Label text="Step 2" className="mb-1 AlignCenter" />
					<h6 class="db w-full!">Set up Authenticator</h6>
					<p class="db fs95 mb-4">Enter the six-digit token that the authenticator app generated for you.</p>
					<Input size="lg" required componentClass="text-center" className="mb-2" placeholder="Token" bind:value={core.user2FACode} on:enterKey={() => core.submit2FA()} />
					<Button text="Confirm" size="lg" icon="arrow-right" iconAlign="right" iconSize={8} iconSizeH={8} className="w-full!" validate="_2faEnterNew" onClick={() => core.submit2FA()} />
				</div>
			</div>
		</div>
	</div>
	<Link text={_.GetLabel('cancel')} kind="default" className="loginNote AlignCenter" onClick={() => handleCancel()} />
{/if}
