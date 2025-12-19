<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, SvgIcon, Input } from '$lib/services/elements';
	import { forceuserLogoff, handleInvite, storage, type LoginURLObject, LoginInterface } from '../services';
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
			$LoginInterface.state = eLoginStates.Login;
			$LoginInterface.ui.loginAttempted = false;
			//_LoginInterface.state === eLoginStates.Login && !_LoginInterface.ui.loginAttempted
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
	<div class="_login ac-c w-full! b-r md:px-0 flex flex-col items-center px-3 pt-3">
		<!-- SESSION EXPIRED MESSAGE -->
		{#if sessionExpired}
			<div class="w-full! bg-blur-thin b-r p-3">
				<SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
				<span class="db w-full! fs120 t-6 mb-2 text-center">Session expired</span>
				<span class="db mb-3 text-center">Your session has expired due to inactivity.</span>
				<Button text={_.GetLabel('login')} kind="primary" size="xl" className="w-full!" onClick={expirationLogin} />
			</div>
		{:else}
			<!-- NORMAL LOGIN SCREEN -->
			{#if !$accountInformation.isLoggedIn}
				<div class="w-full! flex flex-col gap-1" style="min-width:320px">
					<div class="mb-4 flex flex-col gap-1">
						<h5 class="m0 p0">Welcome back</h5>
						<span class="fs100 lh-sm t-5">Enter your username and password.</span>
					</div>
					<div class="login_passFieldW relative flex flex-row">
						<Input
							required="silent"
							rejectPattern={Regex.Email()}
							on:rejectPattern={() => core.loginUserNameIsEmailError()}
							placeholder="Username..."
							componentClass={bioPassword ? 'btr0 bbr0' : ''}
							bind:value={core.user}
							size="xl"
							autoFocus
							maxLength="20"
						/>
						{#if bioPassword}
							<span
								class="bg-input c-p b-r btl0 bbl0 b-1 bl-0 h-default flex items-center justify-center px-3 py-2 opacity-100!"
								data-tip="Use Passkeys to log into your account"
								style="opacity:1 !important;"
								on:click={() => core.sendPasskey(core.user)}
								on:keyup={(e) => {
									if (e.key === 'Enter') {
										core.sendPasskey(core.user);
									}
								}}
								role="button"
								tabindex="0"
								class:disabled={!core.user}
							>
								<SvgIcon icon="biometric" className="text-default" />
							</span>
						{/if}
					</div>

					<Input required="ignorePattern" hideErrorMessage type="password" placeholder="Password..." bind:value={core.pass} size="xl" on:enterKey={() => (core.pass ? core.userLogin() : undefined)} />
					<!-- <p class="loginNote">Never share your login credentials with anyone else.</p> -->
					<Button text={_.GetLabel('login')} validate="_login" kind="primary mt-3" size="xl" className="w-full!" on:submit={() => core.userLogin()} />
				</div>

				<Link
					text="Forgot Password ?"
					className="loginNote pb-0 mb-0"
					kind="default"
					onClick={async () => {
						await loginStateSwitch(eLoginStates.Reset);
					}}
				/>

				{#if $route.params.invite}
					<Link
						text="Cancel Invite"
						className="loginNote p-0 mt-2"
						kind="default"
						onClick={() => {
							goto('/login');
						}}
					/>
				{/if}
			{:else}
				<div class="mb-4 flex flex-col gap-1 self-start">
					<h5 class="m0 p0 text-capitalize">Hi, {String($accountInformation.firstName ?? 'User')}</h5>
					<span class="fs100 lh-sm t-5">Your session is active. Please proceed to the dashboard or logoff.</span>
				</div>

				<Button text="Proceed" kind="primary" size="lg" className="w-full! mb-1" onClick={() => goto('/')} />
				<Button text="Logoff" kind="primary wire" size="lg" className="w-full!" onClick={() => forceuserLogoff()} />
				<!-- <Button text="Switch" kind="primary" size="lg" className="w-full!" onClick={switchUser} /> -->
			{/if}
		{/if}
	</div>
{/if}

<style>
	._login {
		max-width: 450px;
	}

	.login_passFieldW {
	}
</style>
