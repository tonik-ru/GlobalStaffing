<script lang="ts">
	import ContentLoader from '../ContentLoader.svelte';
	export let state: 'terms' | 'user' | 'security' | 'verification' = 'terms';
	let width = '100%';
</script>

<div class="mx-auto flex w-full max-w-lg min-w-auto flex-col px-4 py-6 lg:min-w-[500px]">
	{#if state === 'terms'}
		<div class="flex w-full flex-col">
			<div class="mb-8 flex flex-col items-center gap-3">
				<ContentLoader width="64" height="64" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="16" width="64" height="64" />
				</ContentLoader>
				<ContentLoader width="200" height="60" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="4" width="200" height="28" />
					<rect x="0" y="40" rx="3" width="200" height="16" />
				</ContentLoader>
			</div>
			<div class="mx-auto mb-8 flex w-full max-w-[380px] flex-col gap-4">
				<ContentLoader {width} height="100" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="16" width="100%" height="100" />
				</ContentLoader>
				<ContentLoader {width} height="100" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="16" width="100%" height="100" />
				</ContentLoader>
			</div>
			<ContentLoader {width} height="52" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
				<rect x="0" y="0" rx="12" width="100%" height="52" />
			</ContentLoader>
		</div>
	{:else if state === 'user'}
		<div class="flex w-full flex-col">
			<div class="mb-6 flex flex-col items-center gap-3">
				<ContentLoader width="64" height="64" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="16" width="64" height="64" />
				</ContentLoader>
				<ContentLoader width="220" height="60" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="4" width="220" height="28" />
					<rect x="0" y="40" rx="3" width="220" height="16" />
				</ContentLoader>
			</div>
			<div class="mb-6 flex items-center justify-center gap-2">
				<ContentLoader width="140" height="32" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<circle cx="16" cy="16" r="16" />
					<rect x="40" y="14" rx="2" width="32" height="4" />
					<circle cx="88" cy="16" r="16" />
					<rect x="112" y="14" rx="2" width="32" height="4" />
					<circle cx="160" cy="16" r="16" />
				</ContentLoader>
			</div>
			<div class="flex w-full flex-col gap-4">
				<div class="grid grid-cols-2 gap-3">
					<ContentLoader width="100%" height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="8" width="100%" height="56" />
					</ContentLoader>
					<ContentLoader width="100%" height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="8" width="100%" height="56" />
					</ContentLoader>
				</div>
				<ContentLoader {width} height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="8" width="100%" height="56" />
				</ContentLoader>
				<ContentLoader {width} height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="8" width="100%" height="56" />
				</ContentLoader>
				<ContentLoader {width} height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="8" width="100%" height="56" />
				</ContentLoader>
				<div class="grid grid-cols-2 gap-3">
					<ContentLoader width="100%" height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="8" width="100%" height="56" />
					</ContentLoader>
					<ContentLoader width="100%" height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="8" width="100%" height="56" />
					</ContentLoader>
				</div>
				<ContentLoader {width} height="52" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="12" width="100%" height="52" />
				</ContentLoader>
			</div>
		</div>
	{:else if state === 'security'}
		<div class="flex w-full flex-col">
			<div class="mb-6 flex flex-col items-center gap-3">
				<ContentLoader width="64" height="64" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="16" width="64" height="64" />
				</ContentLoader>
				<ContentLoader width="200" height="60" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="4" width="200" height="28" />
					<rect x="0" y="40" rx="3" width="200" height="16" />
				</ContentLoader>
			</div>
			<div class="mb-6 flex items-center justify-center gap-2">
				<ContentLoader width="140" height="32" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<circle cx="16" cy="16" r="16" />
					<rect x="40" y="14" rx="2" width="32" height="4" />
					<circle cx="88" cy="16" r="16" />
					<rect x="112" y="14" rx="2" width="32" height="4" />
					<circle cx="160" cy="16" r="16" />
				</ContentLoader>
			</div>
			<div class="flex w-full flex-col gap-4">
				<ContentLoader {width} height="16" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="3" width="100%" height="16" />
				</ContentLoader>
				{#each [1, 2, 3] as _}
					<div class="flex flex-col gap-2">
						<ContentLoader {width} height="48" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
							<rect x="0" y="0" rx="8" width="100%" height="48" />
						</ContentLoader>
						<ContentLoader {width} height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
							<rect x="0" y="0" rx="8" width="100%" height="56" />
						</ContentLoader>
					</div>
				{/each}
				<div class="mt-2 flex gap-3">
					<ContentLoader width="25%" height="52" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="12" width="100%" height="52" />
					</ContentLoader>
					<ContentLoader width="75%" height="52" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="12" width="100%" height="52" />
					</ContentLoader>
				</div>
			</div>
		</div>
	{:else if state === 'verification'}
		<div class="flex w-full flex-col">
			<div class="mb-6 flex flex-col items-center gap-3">
				<ContentLoader width="64" height="64" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="16" width="64" height="64" />
				</ContentLoader>
				<ContentLoader width="200" height="60" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="4" width="200" height="28" />
					<rect x="0" y="40" rx="3" width="200" height="16" />
				</ContentLoader>
			</div>
			<div class="mb-6 flex items-center justify-center gap-2">
				<ContentLoader width="140" height="32" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<circle cx="16" cy="16" r="16" />
					<rect x="40" y="14" rx="2" width="32" height="4" />
					<circle cx="88" cy="16" r="16" />
					<rect x="112" y="14" rx="2" width="32" height="4" />
					<circle cx="160" cy="16" r="16" />
				</ContentLoader>
			</div>
			<div class="flex w-full flex-col items-center gap-4">
				<ContentLoader width="280" height="16" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<rect x="0" y="0" rx="3" width="280" height="16" />
				</ContentLoader>
				<div class="flex w-full flex-col gap-3">
					<div class="flex flex-col gap-1">
						<ContentLoader width="80" height="12" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
							<rect x="0" y="0" rx="2" width="80" height="12" />
						</ContentLoader>
						<ContentLoader {width} height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
							<rect x="0" y="0" rx="8" width="100%" height="56" />
						</ContentLoader>
					</div>
					<div class="flex flex-col gap-1">
						<ContentLoader width="70" height="12" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
							<rect x="0" y="0" rx="2" width="70" height="12" />
						</ContentLoader>
						<ContentLoader {width} height="56" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
							<rect x="0" y="0" rx="8" width="100%" height="56" />
						</ContentLoader>
					</div>
				</div>
				<div class="mt-2 flex w-full gap-3">
					<ContentLoader width="25%" height="52" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="12" width="100%" height="52" />
					</ContentLoader>
					<ContentLoader width="75%" height="52" primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
						<rect x="0" y="0" rx="12" width="100%" height="52" />
					</ContentLoader>
				</div>
			</div>
		</div>
	{/if}
</div>
