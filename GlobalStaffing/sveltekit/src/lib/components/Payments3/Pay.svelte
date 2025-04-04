<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eTestingLevel } from '$lib/services/misc/types';
	import _ from '$lib/services/utilities/languages';
	import { onMount } from 'svelte';
	import { Dates } from '$lib/services/utilities/dates';
	import { device, hover, hoverClass } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
	import { Validate } from '$lib/services/utilities/validate';
    import { getUserStorage, setUserStorage } from '$services/utilities/storage';
	
	import { NewRecipient, NewProfile, eSpritzUI } from './services';
	import { permissions } from '$lib/services/utilities/permissions';
	import { PaymentsInterface, Payments, initWizardType } from './services';

    import Dropdown from '$elements/Dropdown.svelte';
    import Label from '$elements/Label.svelte';
    import Tip from '$elements/Tip.svelte';
    import Button from '$elements/Button.svelte';
    import Input from '$elements/Input.svelte';
    import ToggleSwitch from '$elements/ToggleSwitch.svelte';
    import SvgIcon from '$elements/SvgIcon.svelte';
    import RegexMatch from '$elements/RegexMatch.svelte';
	import WalletConfig from './Components/WalletConfig.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';
    
    
	// import RecipientInformation from './RecipientInformation.svelte';
    // import Destination from './Components/Destination.svelte';
	// import EditDestination from './Components/EditDestination.svelte';
	// import SpritzConfig from './Components/SpritzConfig.svelte';
	// import SpritzAppDestination from './Components/SpritzAppDestination.svelte';
	// import PaymentWizardLoader from '../loaders/components/PaymentWizardLoader.svelte';

	const payments = new Payments();
	let isMounted = false;
	let acMobileModalOpen = false;

    $: recipientsSortType = getUserStorage('recipientsSortType') ?? 0;
    $: recipientsSorted = $PaymentsInterface?.recipients?.filter((i) => !i._hidden).sort((a, b) => recipientsSortType == 1 ? (a.lastTransactionDt < b.lastTransactionDt ? 1 : -1) : (a.name < b.name ? -1 : 1)) ?? [];



	onMount(async () => {
		// handleSourceAccounts();
		isMounted = true;
	});

	// $: handleSourceAccounts = () => {
	// 	return $PaymentsInterface.objects.fromAccounts.filter((i: Partial<iAccountView3>) => i.type == 1 || i.type == 2);
	// };

	
	const handleRecentPayeeSelect = async (recipient) => {
		// debugger;
		// $PaymentsInterface.recipient.id = recipient.id;
		// $PaymentsInterface.recipient.name = recipient.name;
		// const valid = Validate('wiz_transfer');
		// if (valid) {
		// 	await payments.navigate(true);
		// } else {
		// 	showRecentPayees = false;
		// }
	};
</script>

{#if isMounted}
        <Dropdown
            size="xl"
            search
            required
            placeholder={$PaymentsInterface.accounts.fromList.length ? 'Select Source' : 'No Funded Accounts Available'}
            accounts={$PaymentsInterface.accounts.fromList}
            label="Source of payment *"
            bind:selectedValue={$PaymentsInterface.transaction.fromAccountID}
            disabled={!$PaymentsInterface.accounts.fromList.length}
            on:select={() => $PaymentsInterface.payInit()}
        />

        <div class="d-flex flex-column gap-2">
            <div class="d-flex jc-between gap-1">

                {#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
                    <div class="d-flex flex-column">
                        <span class="d-flex flex-row gap-2 ai-c">
                            <Label text="Who are you paying? *" className="m0 p0" />
                            <Tip title="Recipients" tooltip="Give a name/tag to your recipient's destination (wallet, bank etc.) in order to find transactions easier." />
                        </span>
                        <span class="db fs80 text-muted lh-sm ">Type a new recipient's name or select existing from the list</span>
                    </div>
                    <!-- {#if recentPayees.length && !$PaymentsInterface.ui.settings.isInvoice}
                        <div>
                            <Button
                                kind="white"
                                icon="addressbook"
                                size={$device.desktop ? 'xs' : 'md'}
                                className={showRecentPayees ? 'active' : ''}
                                text="Recent"
                                onClick={() => (showRecentPayees = !showRecentPayees)}
                            />
                        </div>
                    {/if} -->
                {:else}
                    <div class="d-flex flex-column">
                        <span class="d-flex flex-row gap-2 ai-c">
                            <Label text="Recipient destination address" className="m0 p0" />
                        </span>
                        <span class="db fs80 text-muted lh-sm ">Enter recipient's wallet address, receiving coin and network</span>
                    </div>
                {/if}

                {#if !$PaymentsInterface.ui.settings.isInvoice}
                    <ToggleSwitch
                        label="Quick Pay"
                        size="sm"
                        icon="bolt"
                        iconSize={16}
                        data-tip="Skip Recipient"
                        className="t-5 text-neutral mt-1 {$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient ? 'text-primary' : ''}"
                        bind:checked={$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
                        on:change={() => {
                            $PaymentsInterface.ui.settings.paymentWizard.newRecipient = false;
                            $PaymentsInterface.recipient.name = '';
                            initWizardType();
                        }}
                    />
                {/if}
            </div>

            <!-- {#if showRecentPayees}
                <div class="d-flex flex-column b-1 p-2 b-r mt-1 mb-3">
                    <Label text="Recent Paid Addresses" className="px-2 pt-1" />
                    <div class="d-flex flex-column gap-2 gap-lg-1">
                        {#each recentPayees as recipient}
                            <div
                                class="d-flex jc-between ai-c h-default p-2 b-r c-p recentPayee m-b-1"
                                on:click={() => handleRecentPayeeSelect(recipient)}
                                on:keypress={() => handleRecentPayeeSelect(recipient)}
                                role="button"
                                tabindex="0"
                            >
                                <div class="d-flex flex-column gap-1 fs90">
                                    <span class="t-6 lh-sm d-flex gap-1 ai-c jc-s">
                                        {recipient.name}
                                        {#if recipient.tag}
                                            <span class="bg-default br-100 fs80 lh-1 p-1 tt-c">{recipient.tag}</span>
                                        {/if}
                                    </span>
                                    <div class="d-flex gap-1 fs90 lh-1">
                                        <span class="">Last paid {Dates.TimeAgo(recipient.lastTransactionDt)}</span>
                                        <span class="text-muted-light">|</span>
                                        <span class="">{FormatString.Currency(recipient.profilesFull[0].lastAmount)}</span>
                                    </div>
                                </div>
                                <div class="d-flex opacity-0">
                                    <Button kind="white" text="Pay Again" size="xs" />
                                </div>
                            </div>
                        {/each}
                    </div>
                </div>
            {/if} -->

            {#if !$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
                <!-- {#if $PaymentsInterface?.recipients?.length} -->
                    <div class="d-flex flex-row gap-0">
                        <Dropdown
                            items={recipientsSorted}
                            placeholder="Select recipient"
                            itemsConstructor="text:name,value:id,value2:_addresses,tag:tag"
                            elementClass="{$PaymentsInterface?.recipient?.id ? "btr0 bbr0" : ""}"
                            size="xl"
                            required
                            search
                            dropdownMinWidth={650}
                            bind:selectedValue={$PaymentsInterface.recipient.id}
                            on:select={() => {
                                payments.recipientSelect();
                            }}
                        >
                            <svelte:fragment slot="dropdownItem" let:item>
                                {#if item}
                                    <div class="ddCustomRecipients d-flex flex-row gap-1 ai-c jc-between w100 overflow-hidden" use:hoverClass>
                                        <div class="d-flex flex-column gap-1 ai-s overflow-hidden text-truncate">
                                            <div class="d-flex flex-row gap-1 ai-c jc-s">
                                                {item.name}
                                                {#if item.tag}
                                                    <span class="bg-default br-100 fs75 lh-1 py-1 px-2 tt-c t-5 ">{item.tag}</span>
                                                {/if}
                                            </div>
                                            <div class="fs80 d-flex flex-row gap-1 ai-c jc-s">
                                                {#each item.profilesFull.filter((i) => i.active && i.toCoinCode && i.toAddress ) as profile}
                                                    <span class="d-flex flex-row gap-1 ai-c jc-s lh-1"><SvgIcon size={11} showCoinCode={false} coinCode={profile.toCoinCode} /> {profile.toAddress.slice(-4)}</span>
                                                {/each}
                                            </div>
                                            <div class="d-none">
                                                {JSON.stringify(item.profilesFull)}
                                            </div>
                                        </div>
                                        
                                        <div class="d-flex flex-row gap-2">
                                            <div class="ddRecipientsActions d-flex flex-row b-1 b-r">
                                                <Button tip="Edit recipient" kind="transparent" icon="pencil-square-o" iconSize={12} size="xxs" onClick={(event) => {
                                                   event?.preventDefault();
                                                   event?.stopPropagation();
                                                    payments.recipientEdit(item.id);
                                                }} />
                                                <Button tip="Remove recipient" kind="transparent" icon="trash-o" iconSize={12} size="xxs" onClick={(event) => {
                                                    event?.preventDefault();
                                                    event?.stopPropagation();
                                                    payments.recipientRemove(item.id);
                                                }} />
                                            </div>
                                            {#if !String(item.lastTransactionDt).startsWith('000')}
                                                <div class="d-flex flex-column gap-0 fs80 text-end  flex-shrink-0" style="min-width: 0;">
                                                    <span class="fs75 text-muted lh-sm">Last Used</span>
                                                    <span class="fs80 lh-sm">{Dates.TimeAgo(item.lastTransactionDt)}</span>
                                                </div>
                                            {/if}
                                            
                                        </div>

                                    </div>
                                    
                                {/if}
                            </svelte:fragment>
                            <svelte:fragment slot="searchRightSlot">
                                <div class="d-flex flex-column gap-1 ai-c" style="width: 95px; min-width: 95px;">
                                    <span class="fs75 lh-1 text-muted t-5">
                                        Sort By
                                    </span>
                                <ToggleButton
                                    nav={true}
                                    className="w100 zoom-09"
                                    buttonClass="fs80"
                                    size="xs"
                                    items={[{text: 'A-Z', value: 0}, {text: 'Used', value:1 }]}
                                    bind:selectedValue={recipientsSortType}
                                    on:select={(e) => {
                                        setUserStorage('recipientsSortType',recipientsSortType);
                                    }}
                                    />
                                </div>
                            </svelte:fragment>
                        </Dropdown>
                        <!-- <Input
                            id="wizardRecipient"
                            className="flex-1"
                            componentClass="fs100 t-5 {$PaymentsInterface.recipient?.name && $PaymentsInterface.recipient?.id ? "btr0 bbr0" : ""}"
                            size="xl"
                            required="silent"
                            max="1"
                            placeholder="Existing or new recipient's name..."
                            disabled={$PaymentsInterface.ui.settings.paymentWizard.ignoreRecipient}
                            bind:value={$PaymentsInterface.recipient.name}
                            bind:acItemNoMatch={$PaymentsInterface.ui.settings.paymentWizard.newRecipient}
                            bind:acSelect={$PaymentsInterface.recipient.id}
                            bind:acMobileModalOpen
                            on:select={() => {
                                payments.recipientSelect();
                            }}
                            autoComplete={$PaymentsInterface?.recipients?.filter((i) => !i._hidden) ?? []}
                            acItem2OptionIcon="trash-o"
                            acItem2OptionText="Remove"
                            on:acItem2OptionClick={(i) => payments.recipientRemove(i.detail)}
                            acItem1OptionIcon="pencil-square-o"
                            acItem1OptionText="Edit"
                            on:acItem1OptionClick={(i) => payments.recipientEdit(i.detail.id)}
                            acConstructor="text:name,value:id,value2:_addresses,tag:tag"
                            acItemsLabel="Recipients in your address book"
                            acItemDetailsShow="toggle"
                            acItemDetailsArrayKey="profilesFull"
                            acItemDetailsKey="toAddress"
                            acItemDetailsFilter={[{ active: true }]}
                            acItemDetailsMaxLength={4}
                            acItemDetailsMaxLengthReverse
                            acItemDetailsWrapClass="fs80 bg-default px-1 py-1 br-100 lh-1"
                            acItemDetailsCoinCodeKey="toCoinCode"
                            actItemDetailsArrayMaxLength={7}
                        > 
                            <svelte:fragment slot="acTop">
                                {#if $PaymentsInterface.recipient.name}
                                    <RegexMatch regexReject={/^(?=.*[0-9])(?=.*[a-zA-Z])([a-zA-Z0-9]+)$/gi} value={$PaymentsInterface.recipient.name}>
                                        <div
                                            class="d-flex flex-row gap-1 p-3 bg-default h-primary c-p"
                                            role="button"
                                            tabindex="0"
                                            on:click={() => {
                                                payments.paySomeoneNew();
                                                acMobileModalOpen = false;
                                            }}
                                        >
                                            <SvgIcon icon="user-add" size={20} />
                                            <span class="fs110">
                                                Pay someone new: <b>{$PaymentsInterface.recipient.name}</b>
                                            </span>
                                        </div>
                                    </RegexMatch>
                                {/if}
                            </svelte:fragment>
                        </Input> -->
                        {#if $permissions.recipients}
                            {#if $PaymentsInterface.recipient.id}
                                <Button tip="Edit recipient" text="" kind="default wire" className="btl0 bbl0 bl-0 px-0" style="width:55px; min-width: 55px;" icon="pencil-square-o" size="xl" onClick={() => payments.recipientEdit($PaymentsInterface.recipient.id)} />
                            {/if}
                            <Button tip="Add new recipient" text="" kind="{$PaymentsInterface.recipients?.length ? "default" : "primary light"}" style="width:55px; min-width: 55px;" className="px-0 ms-2" icon="outline/user-plus" iconSize={14} size="xl" onClick={() => payments.recipientNew()} />
                        {/if}
                    </div>
                    <div class="d-flex flex-column mt-3">
                        <Label text="Available destinations *" className="m0 p0" />
                        <div class="d-flex flex-row gap-0 mt-2">
                            <Dropdown 
                                size="xl"
                                search
                                required
                                elementClass="{$PaymentsInterface.transaction.toProfileID ? "btr0 bbr0" : ""}"
                                placeholder="Select recipient's destination"
                                addonFlexDirection="column"
                                items={$PaymentsInterface.recipient?.profilesFull?.filter((i) => i.active) ?? []}
                                itemAddonSubText="toAddress"
                                itemAddonSubTextClass="text-truncate"
                                itemSvgCoinCodeKey="toCoinCode"
                                itemsConstructor="text:name,value:id,value2:toAddress,tag:tag"
                                dropdownMinWidth={650}
                                bind:selectedValue={$PaymentsInterface.transaction.toProfileID}
                                on:select={() => $PaymentsInterface.payInit()}
                            >
                                <svelte:fragment slot="dropdownItem" let:item>
                                    {#if item}
                                        <div class="ddCustomRecipients d-flex flex-row gap-2 ai-c">
                                            <div class="d-flex flex-row gap-2 ai-c py-1">
                                                <SvgIcon showCoinCode={false} coinCode={item?.toCoinCode} />
                                                <div class="d-flex flex-column gap-1">
                                                    <span class="lh-1">{item?.name || 'Unknown'}</span>
                                                    <span class="fs80 text-neutral text-truncate lh-1">{item?.toAddress}</span>
                                                </div>
                                            </div>

                                            <div class="d-flex flex-row gap-2 ms-auto">
                                                <div class="ddRecipientsActions d-flex flex-row b-1 b-r">
                                                    <Button tip="Edit Destionation" kind="transparent" icon="pencil-square-o" iconSize={12} size="xxs" onClick={(event) => {
                                                        event?.preventDefault();
                                                        event?.stopPropagation();
                                                        payments.recipientDestinationsEdit(item.id);
                                                    }} />
                                                    <Button tip="Remove Destination" kind="transparent" icon="trash-o" iconSize={12} size="xxs" onClick={(event) => {
                                                        event?.preventDefault();
                                                        event?.stopPropagation();
                                                        payments.recipientDestinationsRemove(item);
                                                    }} />
                                                </div>
                                                {#if !String(item.lastTransaction).startsWith('000')}
                                                    <div class="d-flex flex-column gap-0 fs80 text-end  flex-shrink-0" style="min-width: 0;">
                                                        <span class="fs75 text-muted lh-sm">Last Used</span>
                                                        <span class="fs80 lh-sm">{Dates.TimeAgo(item.lastTransaction)}</span>
                                                    </div>
                                                {/if}
                                                
                                            </div>

                                        </div>
                                    {/if}
                                </svelte:fragment>
                            </Dropdown>
                            {#if $permissions.recipients && $PaymentsInterface.recipient?.id}
                                {#if $PaymentsInterface?.transaction?.toProfileID}
                                    <Button tip="Edit Destinations" text="" kind="default wire" className="btl0 bbl0 bl-0 px-0" style="width:55px; min-width: 55px;" icon="pencil-square-o" size="xl" onClick={() => payments.recipientDestinationsView($PaymentsInterface.recipient.id)} />
                                {/if}
                                <Button tip="Add new destination" text="" kind="{$PaymentsInterface.recipient?.profilesFull?.filter((i) => i.active).length ? "default" : "primary light"}" style="width:55px; min-width: 55px;" className="px-0 ms-2" icon="outline/wallet-add" iconSize={14} size="xl" onClick={() => payments.recipientDestinationsNew($PaymentsInterface.recipient.id)} />
                            {/if}
                        </div>
                    </div>
                
                    {#if $PaymentsInterface.transaction._profile?.toAddress === ""}
                        <div class="flex-1 w100 mt-3">
                            <!-- pattern={walletAddrPattern} -->
                            <!-- clearValueOnDisable={$PaymentsInterface.ui.settings.destinations.mode !== eDestinationsWizard.Edit}
                            disabled={$NewProfile._dynamicWallet || $PaymentsInterface.ui.settings.destinations.mode === eDestinationsWizard.Edit} -->
                            <Input
                                label="Wallet Address *"
                                required
                                bind:value={$NewProfile.toAddress}
                            />
                        </div>
                    {/if}

            {:else}
                <div class="d-flex flex-column w100 flex-1 gap-3" style="min-width: 0;">
                    <WalletConfig />
                </div>	
            {/if}
        </div>
        <!-- NEW RECIPIENT -->
        <!-- {#if $PaymentsInterface.ui.wizardStep == 2}
            {#if $PaymentsInterface.ui.newRecipient || $PaymentsInterface.ui.editRecipient}
                <RecipientInformation bind:NewRecipient={$NewRecipient} bind:payments />
            {:else if !$PaymentsInterface.ui.wizardSkipSteps.includes(2)}
                <div class="col-12">
                    {#if $PaymentsInterface.ui.isSpritz}
                        {#if $SpritzApp.ui.step === eSpritzUI.SelectApp}
                            <EditDestination bind:profile={$NewProfile} bind:NewRecipient={$NewRecipient} />
                        {:else if $SpritzApp.ui.step === eSpritzUI.SelectProfile}
                            <SpritzAppDestination bind:spritzData={$SpritzApp.spritzApps} {payments} type="profile" />
                        {:else}
                            <SpritzConfig />
                        {/if}
                    {:else}
                        {#if ($PaymentsInterface.ui.newProfile || $PaymentsInterface.ui.editProfile) && !$PaymentsInterface.ui.selectDestination} -->
                            <!-- NEW PROFILE AND EDIT PROFILE-->
                            <!-- <div id="profileEdit" class="row g-3">
                                <EditDestination bind:profile={$NewProfile} bind:NewRecipient={$NewRecipient} />
                            </div>
                        {:else if $PaymentsInterface.ui.selectDestination}
                            <Label text="Recipient's payment destinations" />
                            {#if $PaymentsInterface.recipient.data && Array.isArray($PaymentsInterface.recipient.data.recipients)}
                                <TicketsGroup
                                    required={$PaymentsInterface.recipient.data.recipients[0].profilesFull?.length > 0}
                                    group={String($PaymentsInterface.recipient.id)}
                                    bind:value={$PaymentsInterface.profile.id}
                                    className="d-flex flex-column gap-2 ns"
                                    on:select={() => payments.navigate(true)}
                                >
                                    {#each $PaymentsInterface.recipient.data.recipients[0].profilesFull as profile}
                                        {#if profile.active}
                                            <Destination
                                                selectable
                                                bind:recipient={$PaymentsInterface.recipient.data.recipients[0]}
                                                bind:profile
                                                bind:selectedProfileID={$PaymentsInterface.profile.id}
                                                editProfileFunction={() => payments.wizardEditProfile(profile.id)}
                                                removeProfileFunction={() => payments.wizardRemoveProfile(profile)}
                                                archiveProfileFunction={() => payments.wizardArchiveProfile(profile)}
                                            />
                                        {/if}
                                    {/each}
                                </TicketsGroup>
                            {/if}
                        {:else if $PaymentsInterface.ui.enterDynamicWalletAddress}
                            <Input label="Wallet Address *" required clearValueOnDisable bind:value={$PaymentsInterface.ui.dynamicWalletAddress} />
                        {:else}
                            <PaymentWizardLoader />
                        {/if}

                        {#if !$PaymentsInterface.ui.newProfile && !$PaymentsInterface.ui.editProfile && !$PaymentsInterface.ui.enterDynamicWalletAddress}
                            <Button
                                text={$PaymentsInterface.ui.newProfile ? 'Select Existing Destintation' : 'Add Another Destination'}
                                kind="default"
                                icon={$PaymentsInterface.ui.newProfile ? 'arrow-left' : 'add-plus'}
                                iconSize={20}
                                className="w100 mt-3"
                                size="xl"
                                onClick={() => {
                                    payments.addAnotherDestination();
                                }}
                            />
                        {/if}
                    {/if}
                </div>
            {/if}
        {/if} -->
{/if}

<style>
	:global(.wiz_am_sw) {
		position: absolute;
		top: calc(50% - 25px);
		right: 0;
	}

	:global(.wiz_cc_dd) {
		top: 0px;
		right: 0;
	}
    
	/* ==========================================================================
    DESKTOP ONLY
    ========================================================================== */
	@media (min-width: 992px) {
        .recentPayee:hover > div {
            opacity: 1 !important;
		}
        :global(.ddRecipientsActions) {
            opacity: 0 !important;
        }
        :global(.ddCustomRecipients:hover .ddRecipientsActions) {
            opacity: 1 !important;
        }
	}
</style>
