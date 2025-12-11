<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, SvgIcon } from '$lib/services/elements';
	import { forceuserLogoff, handleInvite } from '../services';
	import { scale } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
</script>

<div in:scale|global={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="_invite ac-c !w-full b-r ss bg-blur flex flex-col items-center p-5">
	<SvgIcon icon="app/cactus.svg" size={80} className="AlignCenter mb-2" />
	<span class="db !w-full fs120 t-6 mb-2 text-center">Invitation</span>
	<span class="db mb-4 text-center"> You have been invited to access a customer account. Accept the invitation by either logging in with your existing account or register a new user account. </span>
	<hr class="dt !w-full fl cb mt-2" />
	<div class="row !w-full">
		<div class="col-lg-6 col-12">
			<span class="AlignCenter fs110 t-6 mt-3">Existing Users</span>
			<span class="AlignCenter fs80 t-4 mt-1 mb-3 text-center">You will be able to select a customer account during login.</span>
			<Button text={_.GetLabel('login')} kind="primary" size="lg" className="!w-full mb-2" onClick={() => handleInvite('login')} />
		</div>
		<div class="col-lg-6 col-12">
			<span class="AlignCenter fs110 t-6 mt-3">New Users</span>
			<span class="AlignCenter fs80 t-4 mt-1 mb-3 text-center">New user will linked to invitation sending customer account.</span>
			<Button text={_.GetLabel('register')} kind="primary" size="lg" className="!w-full" onClick={() => handleInvite('register')} />
		</div>
	</div>
</div>
<Link text={_.GetLabel('cancel')} kind="default" className="loginNote AlignCenter" onClick={() => forceuserLogoff()} />

<style>
	._invite {
		max-width: 600px;
	}
</style>
