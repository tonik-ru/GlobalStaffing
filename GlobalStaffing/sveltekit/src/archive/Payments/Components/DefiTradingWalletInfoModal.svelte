<script lang="ts">
	import Modal from '$lib/components/elements/Modal.svelte';
	import DeFiBadge from '$lib/components/Dashboard/components/DeFiBadge.svelte';
	export let open: boolean = false;
</script>

<Modal bind:open kind="message" title="DeFi Trading Wallets">
	<p>
		To facilitate transactions through DeFi smart contracts, authorization to withdraw funds from the wallet must be extended to the DeFi protocol. Once authorized, it's important to note that a
		compromised DeFi protocol could potentially withdraw funds at any time.
	</p>

	<p>Withdrawal permissions can be altered at will; however, modifying these permissions involves both time and incurs transaction fees, commonly referred to as gas fees.</p>

	<p>
		For enhanced security, our system employs a proxy wallet strategy. This involves granting the withdrawal permission to a proxy wallet, which then interacts with the DeFi protocol on your behalf.
		This method safeguards your primary wallet but may result in slower transaction times and slightly higher costs, due to the necessity of transferring funds to the proxy wallet before any
		withdrawal by the DeFi protocol can occur.
	</p>

	<p>
		The <b>"DeFi Optimized"</b>
		<DeFiBadge /> wallet option maintains permanent withdrawal permissions until explicitly revoked by the user. This feature facilitates quicker transactions and reduces costs by compromising on security.
	</p>

	<p class="t-6 fs90">
		It is advised not to store funds in a "DeFi Optimized" wallet for extended periods. This wallet type is best suited for immediate coin swaps using DeFi protocols, prioritizing speed and
		cost-efficiency over long-term security.
	</p>
</Modal>
