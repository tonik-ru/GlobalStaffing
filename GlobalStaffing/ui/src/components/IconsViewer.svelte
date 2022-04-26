<script lang="ts">
	import { CUSTOM_DOMAIN } from '../services/utilities/urls';
	const iconFiles = process.env.ICON_FILES;

	function handleMouseOver(event) {
		event.currentTarget.classList.remove('mouseOff');
		event.currentTarget.classList.add('mouseOver');
	}

	function handleMouseLeave(event) {
		event.currentTarget.classList.remove('mouseOver');
		event.currentTarget.classList.add('mouseOff');
	}

	function handleClick(iconFile) {
		const iconName = iconFile.replace('public/content/icons/', '');
		if (navigator.clipboard) {
			navigator.clipboard.writeText(iconName).then(
				() => {
					alert('Copied to clipboard successfully.');
				},
				(err) => {
					alert('Failed to copy the text to clipboard.');
				}
			);
		} else {
			alert("Browser doesn't support clipboard");
		}
	}
</script>

<svelte:head>
	<link rel="stylesheet" src="{CUSTOM_DOMAIN}/ui/public/css/bootstrap.css" />
	<link rel="stylesheet" src="{CUSTOM_DOMAIN}/ui/public/css/bootstrap-low.css" />
</svelte:head>

<div class="content">
	<div class="desc">
		<h1>BBA Icons Package</h1>
		<p class="lead">Click on icons to copy path and name for use in BBA's "SvgIcon" components.</p>
	</div>
	<div class="icon-list">
		<div class="icon-results">
			{#each iconFiles as iconFile}
				<!-- svelte-ignore a11y-mouse-events-have-key-events -->
				<span
					class="icon-results__cell d-flex flex-colunm gap-1 align-items-center justify-content-center"
					on:click={() => handleClick(iconFile)}
					on:mouseover={handleMouseOver}
					on:mouseleave={handleMouseLeave}>
					<img src={`${CUSTOM_DOMAIN}/ui/${iconFile}`} alt={`${iconFile.replace('public/content/icons/', '')}`} />
					<span class="fs70">{iconFile.replace('public/content/icons/', '')}</span>
				</span>
			{/each}
		</div>
	</div>
</div>

<style>
	:global(body) {
		background: rgba(0, 0, 0, 0.1);
	}
	.content {
		max-width: 1366px;
		margin: 100px auto;
		text-align: center;
	}
	.icon-list {
		box-sizing: border-box;
		margin: 50px auto;
		padding-left: 30px;
		padding-right: 30px;
	}
	.icon-results {
		display: grid;
		grid-template-columns: repeat(auto-fill, minmax(70px, 1fr));
		grid-auto-rows: minmax(70px, auto);
		grid-gap: 0.5em;
	}
	.icon-results__cell {
		display: inline-flex;
		flex-direction: column;
		align-items: center;
		justify-content: center;
		transition: background-color 0.4s;
		cursor: pointer;
		border-radius: 8px;
		border: 2px solid transparent;
		box-sizing: border-box;
	}
	.icon-results__cell img {
		width: 50px;
		height: 50px;
	}
	:global(.icon-results__cell.mouseOver) {
		display: none;
		animation-name: shadowIn;
		animation-duration: 0.3s;
		animation-fill-mode: forwards;
	}
	:global(.icon-results__cell.mouseOff),
	:global(.icon-results__cell) {
		animation-name: shadowOut;
		animation-duration: 0.6s;
		animation-fill-mode: forwards;
	}
	@keyframes shadowIn {
		from {
			box-shadow: 0;
		}
		to {
			box-shadow: 0px 3px 6px 0px rgba(0, 0, 0, 0.1), 0px 1px 3px 0px rgba(0, 0, 0, 0.08);
		}
	}
	@keyframes shadowOut {
		from {
			box-shadow: 0px 3px 6px 0px rgba(0, 0, 0, 0.1), 0px 1px 3px 0px rgba(0, 0, 0, 0.08);
		}

		to {
			box-shadow: 0;
		}
	}
</style>
