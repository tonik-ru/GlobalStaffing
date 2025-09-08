<script lang="ts">
	export let text: string = '';
	export let title: string = '';
	export let kind: 'danger' | 'warning' | 'info' | 'success' | 'primary' = 'primary';
	export let className: string = '';

	$: hover = false;
	$: contentEditable = false;

	let clickTimeout;
	let random = Math.floor(Math.random() * 5000);

	const handleQEiClick = async (event) => {
		if (event.isTrusted || contentEditable) {
			var ev = event;
			// Prevent default and stop propagation initially
			event.preventDefault();
			event.stopPropagation();

			// Clear any existing timeout to avoid double invocation
			if (clickTimeout) {
				clearTimeout(clickTimeout);
				clickTimeout = null;
			}

			// Set a timeout to handle the single-click behavior
			clickTimeout = setTimeout(() => {
				// If this code runs, it's a single click
				const ref = ev.target.classList.contains('bbQEi') ? ev.target : ev.target.closest('.bbQEi');
				ref.click(); // Manually trigger the default click behavior
			}, 200);

			// Check if it's a double click
			if (event.detail === 2) {
				// Cancel the timeout since it's a double click
				clearTimeout(clickTimeout);
				clickTimeout = null;

				// Perform double-click specific logic
				contentEditable = true;
				const ref = document.getElementById(`bbQEi-${random}`);
				if (ref) {
					setTimeout(() => {
						ref.focus();
					}, 50);
				}
			}

			// document click set contenteditable to false
			document.addEventListener('click', (e) => handleDocClick(e));
		}
	};
	const handleQEiMouseOver = async () => {
		// const ref = node.target.classList.contains("bbQEi") ? node.target : node.target.closest(".bbQEi");
		hover = true;
	};
	const handleQEiMouseOut = async () => {
		hover = false;
	};

	const handleDocClick = (e) => {
		if (!e.target.closest(`#bbQEi-${random}`)) {
			contentEditable = false;
			document.removeEventListener('click', (e) => handleDocClick(e));
		}
	};

	const handleSave = async (e) => {
		if (e.key === 'Enter') {
			contentEditable = false;
			document.removeEventListener('click', (e) => handleDocClick(e));
		}
		// if ctrl+enter send enter key to make a new line
		debugger;
		if (e.ctrlKey && (e.key === 'Enter' || e.key === '\n')) {
			e.stopPropagation();
			const ref = document.getElementById(`bbQEi-${random}`);
			if (ref) {
				ref.innerText += '\n';
			}
		}
	};
</script>

<div
	id="bbQEi-{random}"
	class="bbQEi d-inline-flex px-1 b-r"
	class:bg-primary={hover && !contentEditable}
	class:bg-primary-text={hover && !contentEditable}
	class:contentEditing={contentEditable}
	on:mouseenter={handleQEiMouseOver}
	on:mouseleave={handleQEiMouseOut}
	on:click={handleQEiClick}
	contenteditable={contentEditable}
	on:keypress|stopPropagation={(e) => e.key === 'Enter' && handleSave(e)}
	role="button"
	tabindex="0"
>
	<slot />
</div>

<style>
	.contentEditing {
		outline: 2px solid rgba(0, 0, 255, 0.381);
		outline-offset: 2px;
	}
</style>
