<script lang="ts">
	import { Button, SvgIcon } from '$lib/services/elements';
	export let clipboard: string;
	export let kind: 'default' | 'primary' | 'secondary' | 'success' | 'danger' | 'warning' | 'info' | 'white' | 'transparent' = 'transparent';
	export let size: 'xxxs' | 'xxs' | 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl' | number = 18;
	export let iconSize: number = 10;
	export let className: string = '';
	export let tooltip: boolean = true;
	let icon = 'clipboard';
	let hcTmr: NodeJS.Timeout;
	let hcTmr2: NodeJS.Timeout;
	let originalIcon = icon;
	const handleClipboard = async () => {
		navigator.clipboard.writeText(clipboard).then(function () {
			icon = '/nopack/animated-fixed-loader';
			clearTimeout(hcTmr);
			hcTmr = setTimeout(function () {
				icon = 'check-black';
				clearTimeout(hcTmr2);
				hcTmr2 = setTimeout(() => {
					icon = originalIcon;
					clearTimeout(hcTmr);
				}, 2000);
			}, 950);
		});
	};
</script>

<Button id="bbClip" data-tip={tooltip ? 'Copy to clipboard' : undefined} {size} {kind} className="bbClip p-1 {className}" onClick={handleClipboard} {icon} {iconSize} {...$$restProps} />
