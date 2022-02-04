<script lang="ts">
    import { onMount } from 'svelte';
    import {Notifications} from './services';
	import {Link, SvgIcon} from '../../services/elements'

	let core_notify = new Notifications;
	let notifications;
	let actionLink;

	onMount(async ()=> {
		notifications = await core_notify.getNotifications();
		if (!notifications) return;
		
		console.log(notifications)

		if (notifications.kycNeeded) {
			actionLink = () => {
				window.location.replace("/login?getKYC")
			}
		}
	});

</script>

{#if notifications}
	<div class="topNotice">
		<Link className="tn_msg d-flex flex-row justify-content-center align-items-center gap-3 td-n" kind="white" onClick={actionLink}>
			<span class="d-flex flex-column lh-1">
				{#if notifications.kycNeeded}
					<span class="t-6 mb-1 fs110"><SvgIcon icon="warning-black" size={13} /> Action Required</span>
					<span class="fs100">Please fill the KYC form before continuing using your account.</span>
				{/if}
			</span>
			<span class="btn btn-default btn-xs">Open KYC</span>
		</Link>
	</div>
{/if}

<style>
	:global(body > form > .topNotice) {display: none;}  /* hides asp.net topnotice, remove once moved fully into svelte */
</style>