<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, Checkbox, Input, Countdown } from '$lib/services/elements';
	import { forceuserLogoff, getCredentials, LoginInterface } from '../services';
	import type { Login } from '../services';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';

	export let core: Login;

	let isMounted = false;

	let _getCredentials;

	onMount(async () => {
		_getCredentials = await getCredentials();
		isMounted = true;
	});

	const browserClipboardReadSupport = navigator && navigator.clipboard && navigator.clipboard.read !== undefined ? true : false;

	const autoClipboardFAGrab = async () => {
		if ($LoginInterface.state === eLoginStates.Enter2fa) {
			const clipboardContents = await navigator.clipboard.readText();
			if (clipboardContents && clipboardContents.length === 6) {
				core.user2FACode = clipboardContents;
			}
		}
	};
</script>

{#if isMounted}
	<div class="_2fa ac-c !w-full bg-blur b-r ss flex flex-col items-center">
		<h5 class="db p30 mb-0 text-center">Two-Factor Authentication</h5>
		<hr class="!w-full m0 p0" />
		<div class="!w-full p30">
			<h6 class="AlignCenter">Enter Your Token</h6>
			<p class="db fs90 text-center">Enter the six-digit token that the app generated for you.</p>
			<div class="_2faTokenB AlignCenter dt">
				<div class="mb-3 flex items-stretch justify-center">
					<div class="w60 relative flex flex-1">
						<Input
							type="search"
							inputmode="numeric"
							selectAll
							autocomplete="off"
							placeholder="Your Token"
							size="xl"
							bind:value={core.user2FACode}
							autoFocus
							className="flex-1"
							componentClass="{browserClipboardReadSupport ? 'btr0 bbr0' : ''} text-center fs130"
							required="silent"
							minLength="6"
							maxLength="6"
							preventPattern={Regex.twoFa()}
							rejectPattern={Regex.twoFa()}
							on:enterKey={() => core.submit2FA()}
						/>
						<Countdown
							isClock
							restartOnReachEnd
							devideFactor={2}
							pulse={4}
							pause={$LoginInterface.ui.pause2FACountDown}
							timeBasedClass={{ timeleft: 3, class: 'danger' }}
							tiny
							reverse
							style="width:25px;"
							className="absolute l-r p-2 m-0 text-muted-light ctd"
							on:done={() => (core.user2FACode = '')}
						/>
					</div>
					{#if browserClipboardReadSupport}
						<Button size="xl" className="btl0 bbl0 b-1 bl-0 px-3" icon="clipboard" kind="white" onClick={autoClipboardFAGrab} data-tip="Paste from clipboard" />
					{/if}
				</div>
				<div class="flex items-center justify-center">
					<Checkbox text="Remember this device" bind:checked={core.rememberDevice} />
				</div>
				<Button text="Confirm" size="xl" className="!w-full mt-3" onClick={() => core.submit2FA()} />
			</div>
			<!-- <span class="bbLink fs75 t-6 text-muted dib text-center AlignCenter mt-3" on:click={() => core.sendPasskey()}>Use Passkeys Authenticator</span> -->
		</div>
	</div>
	{#if _getCredentials && _getCredentials.length}
		<Link text="Link Existing Passkeys" icon="biometric" iconSize={14} className="loginNote AlignCenter mt-1" kind="default" onClick={() => core.linkExistingPasskey()} />
	{/if}
	<Link text="Cancel" className="loginNote AlignCenter {_getCredentials && _getCredentials.length ? 'mt-0 p-0' : ''}" kind="default" onClick={() => forceuserLogoff()} />
{/if}

<style>
	._2fa {
		max-width: 500px;
	}
	._2faCreate {
		max-width: 860px;
	}
	._2faTokenB {
		max-width: 310px;
		width: 310px;
	}
	:global(._2faTokenB button) {
		min-width: 60px;
	}
</style>
