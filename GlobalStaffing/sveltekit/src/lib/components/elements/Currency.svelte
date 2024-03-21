<script lang="ts">

	import {FormatString} from '$lib/services/utilities/format';

	export let amount: number |string;
	export let coinCode: string;
	export let forceCoinCode: boolean = true;
	export let className: string = '';
	
</script>

<span class="{className}">
	{FormatString.Currency(amount, {currency:coinCode, forceCrypto:forceCoinCode})}
</span>