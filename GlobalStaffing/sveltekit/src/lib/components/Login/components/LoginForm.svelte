<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, SvgIcon, Input } from '$lib/services/elements';
	import { forceuserLogoff, handleInvite, storage, type LoginURLObject } from '../services';
	import type { Login } from '../services';
	import { route, accountInformation } from '$lib/services/utilities/stores';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';
	import { removeURLQuery } from '$lib/services/utilities/urls';
	import { goto } from '$app/navigation';
	import { loginStateSwitch } from '../services';

	export let core: Login;
	export let URL: LoginURLObject;

	let isMounted = false;
	let sessionExpired = false;
	let bioPassword = false;

	onMount(async () => {
		/* HANDLE SESSION EXPIRED */
		const sessionexpired = URL?.params ? URL?.params['sessionexpired'] : '';
		if (sessionexpired === '1') {
			sessionExpired = true;
			removeURLQuery('sessionexpired');
		}

		const pk_cookies = storage.getCookiesByNamePrefix('pk_used');
		const pk_localstorage = storage.getLocalStorageItemsByKeyPrefix('pk_used');
		if ((pk_cookies && pk_cookies.length > 0) || (pk_localstorage && pk_localstorage.length > 0)) {
			bioPassword = true;
		}

		if (storage.getCookie('lun') || storage.get('lun')) {
			core.user = storage.getCookie('lun') || storage.get('lun');
		}

		isMounted = true;
	});

	const expirationLogin = () => {
		sessionExpired = false;
	};
</script>

{#if isMounted}
	<div class="_login d-flex flex-column ac-c ai-c w100">
		<!-- SESSION EXPIRED MESSAGE -->
		{#if sessionExpired}
			<div class="bg-white w100 b-r p-4 mb-3 ss">
				<SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
				<span class="db w100 fs120 t-6 text-center mb-2">Session expired</span>
				<span class="db text-center mb-3">Your session has expired due to inactivity.</span>
				<Button text={_.GetLabel('login')} kind="primary" size="xl" className="w100" onClick={expirationLogin} />
			</div>
		{:else}
			<!-- NORMAL LOGIN SCREEN -->
			{#if !$accountInformation.isLoggedIn}
				<div class="w100">
					<div class="login_passFieldW p-r d-flex flex-row">
						<Input
							required="silent"
							rejectPattern={Regex.Email()}
							on:rejectPattern={() => core.loginUserNameIsEmailError()}
							placeholder="Username"
							componentClass="bbl0 bbr0 {bioPassword ? 'btr0' : ''}"
							bind:value={core.user}
							size="xl"
							autoFocus
							maxLength="20"
						/>
						{#if bioPassword}
							<span
								class="bg-input c-p d-flex ai-c jc-c p-3 b-r btl0 bbl0 bbr0 opacity-1"
								data-tip="Use Passkeys to log into your account"
								style="opacity:1 !important;"
								on:click={() => core.sendPasskey(core.user)}
								on:keyup={() => core.sendPasskey(core.user)}
								role="button"
								tabindex="0"
								class:disabled={!core.user}
							>
								<SvgIcon icon="biometric" className="text-default" />
							</span>
							<!-- <Button
								icon="biometric"
								className="btl0 bbl0 bbr0 btn-w1"
								tip="Use Passkeys to log into your account"
								kind="white"
								size="xl"
								onClick={() => core.sendPasskey(core.user)}
								disabled={!core.user}
								iconSize={20}
							/> -->
						{/if}
					</div>

					<Input
						required="ignorePattern"
						hideErrorMessage
						type="password"
						placeholder="Password"
						componentClass="btl0 btr0"
						bind:value={core.pass}
						size="xl"
						on:enterKey={() => (core.pass ? core.userLogin() : undefined)}
					/>

					<p class="loginNote">Never share your login credentials with anyone else.</p>
					<Button text={_.GetLabel('login')} validate="_login" kind="primary" size="xl" className="w100" on:submit={() => core.userLogin()} />
				</div>

				{#if $route.params.invite}
					<Link
						text="Cancel Invite"
						className="loginNote p-0 mt-2"
						kind="white"
						onClick={() => {
							goto('/login');
						}}
					/>
				{/if}

				<Link
					text="Forgot Password ?"
					className="loginNote"
					kind="white"
					onClick={async () => {
						await loginStateSwitch(eLoginStates.Reset);
					}}
				/>
			{:else}
				<Button text="Logoff" kind="primary" size="lg" className="w100" onClick={() => forceuserLogoff()} />
				<!-- <Button text="Switch" kind="primary" size="lg" className="w100" onClick={switchUser} /> -->
			{/if}
		{/if}
	</div>
{/if}

<style>
	._login {
		max-width: 400px;
	}

	.login_passFieldW {
	}
</style>
