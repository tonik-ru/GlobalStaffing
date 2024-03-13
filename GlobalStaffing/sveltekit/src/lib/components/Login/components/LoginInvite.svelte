<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, SvgIcon } from '$lib/services/elements';
	import { forceuserLogoff, handleInvite } from '../services';
	import { scale } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
</script>

<div in:scale={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="_invite d-flex flex-column ac-c ai-c w100 shadow-normal">
	<div class="bg-white w100 b-r p-4 ss">
		<SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
		<span class="db w100 fs120 t-6 text-center mb-2">Invitation</span>
		<span class="db text-center mb-4"> You have been invited to access a customer account. Accept the invitation by either logging in with your existing account or register a new user account. </span>
		<hr class="mt-2 dt w100 fl cb" />
		<div class="row my-3 w100">
			<div class="col-12 col-lg-6">
				<span class="AlignCenter fs110 t-6 mt-3">Existing Users</span>
				<span class="AlignCenter fs80 t-4 mb-3 mt-1 text-center">You will be able to select a customer account during login.</span>
				<Button text={_.GetLabel('login')} kind="primary" size="lg" className="w100 mb-2" onClick={() => handleInvite('login')} />
			</div>
			<div class="col-12 col-lg-6">
				<span class="AlignCenter fs110 t-6 mt-3">New Users</span>
				<span class="AlignCenter fs80 t-4 mb-3 mt-1 text-center">New user will linked to invitation sending customer account.</span>
				<Button text={_.GetLabel('register')} kind="primary" size="lg" className="w100 mb-2" onClick={() => handleInvite('register')} />
			</div>
		</div>
	</div>
	<Link text={_.GetLabel('cancel')} kind="white" className="loginNote AlignCenter" onClick={() => forceuserLogoff()} />
</div>

<style>
	._invite {
		max-width: 600px;
	}
</style>
