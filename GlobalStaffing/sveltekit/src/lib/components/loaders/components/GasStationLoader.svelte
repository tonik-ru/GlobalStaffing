<script lang="ts">
	import { Tip } from '$lib/services/elements';
	import { Lineloader } from '$lib/services/loaders';
</script>

<div class="mt-4 mb-4 flex flex-col gap-2">
	<span class="t-6 dt w-full! mb-1"
		>Fees Center
		<Tip title="Fees Center" text="Fees Center provides information about blockchains current conditions and transaction fees.">
			<span class="h6 db mb-2">Blockchain Gas Prices</span>
			<p>"Gas" is a cost to initiate a transaction of coins between two wallet addresses.</p>
			<p>
				<b>ERC20</b> - Ethereum blockchain processes all stablecoins. Gas is measured in ETH units - GWEIs. Amount of GWEIs needed to make a transaction depends on current load of Ethereum network.
			</p>
			<p>
				<b>Bitcoin</b> - Bitcoin blockchain process only Bitcoins and its gas is measured in Satoshis. Amount of Satoshis needed to make a transaction depends on current load of Bitcoin network and size
				of transaction measured in bytes.
			</p>
			<p>Our gas price analytic will show you current and daily average gas prices.</p>
			<br />
			<span class="h6 db mb-2">Your Fees Account</span>
			<p>Prepaid fees account is used to cover gas expenses along with any fees that might occur while initiating transactions.</p>
		</Tip>
	</span>

	<Lineloader height="50" contentR={25} />

	<span class="flex-break t-6 dt w-full! muted fs90 mb-1">Fees Prices Tracker</span>

	<Lineloader height="100" contentR={5} />
</div>
