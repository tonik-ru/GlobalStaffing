<script lang="ts">
	import fetch from '../../services/utilities/fetch';
	import { createEventDispatcher, onMount } from 'svelte';

	export let regex: RegExp | string | undefined = undefined;
	export let regexReject: RegExp | string | undefined = undefined;
	export let value: any = '';
	export let minLength = 30;
	let match = false;

	const dispatch = createEventDispatcher();

	let mounted = false;
	onMount(async () => {
		checkRegex();
		mounted = true;
	});

	const checkRegex = () => {
		let re;
		if (value && value.length >= minLength) {
			if (regex) {
				re = new RegExp(regex);
				if (re.test(value)) {
					match = true;
				} else {
					match = false;
				}
			} else if (regexReject) {
				re = new RegExp(regexReject);
				if (re.test(value)) {
					match = false;
				} else {
					match = true;
				}
			}
		} else {
			match = true;
		}
	};

	$: {
		if (value && mounted) {
			checkRegex();
		}
	}
</script>

{#if match}
	<slot />
{/if}
