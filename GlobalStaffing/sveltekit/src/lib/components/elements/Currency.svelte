<script lang="ts">
	import { FormatString, number } from '$lib/services/utilities/format';
	export let amount: number | string;
	export let coinCode: string | undefined = undefined;
	export let forceCoinCode: boolean = true;
	export let className: string = '';
	export let approximateAmont: boolean = false;
</script>

<span class={className}>
	{#if approximateAmont && number(amount) > 0}<span style="font-weight: 400 !important;">≈</span>
	{/if}{FormatString.Currency(amount, { currency: coinCode, forceCrypto: forceCoinCode })}
</span>
