<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, Dropzone, Input, ChartsMinimal, Tags, Step, Label, Button, ImageGallery, Context, DataGrid, Checkbox, Device } from '../../services/elements';
	import PageTitle from '../PageTitle.svelte';
	import { isProduction } from '../../services/utilities/general';
	import _ from '../../services/utilities/languages';
	import { accounts } from '../../services/utilities/stores';
	import { getAccounts } from '../Dashboard/services';
	import Dropdown from '../elements/Dropdown.svelte';
	import Tabs from '../elements/Tabs.svelte';
	import { Transactions, TransactionsInterface } from './services';
	import ToggleSwitch from '../elements/ToggleSwitch.svelte';

	const core = new Transactions();

	onMount(async () => {
		if (!isProduction) {
			await getAccounts();
			await core.getUserProfiles();
			core.initData();
		}
	});

	onDestroy(() => {});
</script>

{#if !isProduction}
	<div class="w100">
		<div class="page_top_wTabs">
			<div class="container">
				<div class="content_title wMod">
					<div class="d-flex align-items-center">
						<h2>{_.GetLabel('Transactions')}</h2>
						<div class="ms-3">
							<Dropdown
								items={$accounts.filter((account) => account.type === 1 || account.type === 2)}
								itemsConstructor="text:name,value:address"
								bind:selectedValue={$TransactionsInterface.data.selectedAccount}
								on:select={() => core.transSwitchAcc($TransactionsInterface.data.selectedAccount)} />
						</div>
					</div>
					<div class="switch_tabs w100">
						{#if !$TransactionsInterface.data.hasAid}
							<Tabs
								sub
								tabs={[
									{ name: 'Debit', title: _.GetLabel('Credit/Debits'), icon: 'shield' },
									{ name: 'Schedule', title: _.GetLabel('Scheduled'), icon: 'payees' },
									{ name: 'Financial', title: _.GetLabel('Financial'), icon: 'payees' },
								]}
								bind:activeComponent={$TransactionsInterface.data.activeComponent} />
						{:else}
							<Tabs sub tabs={[{ name: 'Transactions', title: 'Transactions', icon: 'shield' }]} bind:activeComponent={$TransactionsInterface.data.activeComponent} />
						{/if}
					</div>
				</div>
			</div>
		</div>
		<div class="container page_main clearfix">
			<div class="switch_tabs_component">
				<div class="switch_tabs_content">
					<div id="sw_schedule" class="switch_tab_box {$TransactionsInterface.data.activeComponent === 'Schedule' ? 'active' : ''}">
						<div class="row tight scheduleBoxWrp">
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Input
										type="date"
										id="txtScheduleFromDate"
										size="lg"
										label={_.GetLabel('From')}
										autocomplete="off"
										placeholder={_.GetLabel('pFromDate')}
										bind:value={$TransactionsInterface.ui.txtScheduleFromDate} />
								</div>
							</div>
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Input
										type="date"
										id="txtScheduleToDate"
										size="lg"
										label={_.GetLabel('To')}
										autocomplete="off"
										placeholder={_.GetLabel('pToDate')}
										bind:value={$TransactionsInterface.ui.txtScheduleToDate} />
								</div>
							</div>
							<div class="col col-sm-4">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Recipient')}
										id="choScheduleProfile"
										itemsConstructor="text:name,value:id"
										items={$TransactionsInterface.data.profiles}
										bind:selectedValue={$TransactionsInterface.ui.choScheduleProfile} />
								</div>
							</div>
						</div>
						<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(1)} />
						<div id="divResultScheduled" class="trans_results">
							{@html $TransactionsInterface.response.divResultScheduled}
						</div>
					</div>
					<div id="sw_qb" class="switch_tab_box {$TransactionsInterface.data.activeComponent === 'QB' ? 'active' : ''}">
						<div class="row tight scheduleBoxWrp">
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Status')}
										id="cboQBStatus"
										items={[
											{ text: 'Pending', value: '0' },
											{ text: 'Approved', value: '1' },
											{ text: 'Synced', value: '2' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboQBStatus} />
								</div>
							</div>
						</div>
						<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(3)} />
						<div id="divResultQB" class="trans_results">
							{@html $TransactionsInterface.response.divResultQB}
						</div>
					</div>
					<div id="sw_financial" class="switch_tab_box {$TransactionsInterface.data.activeComponent === 'Financial' ? 'active' : ''}">
						<div class="bg-white borderRadius shadow-normal mb-3 fl cb w100">
							<div class="row med p25">
								<div class="col col-12 col-md-3 mb-3 dmb0">
									<Input
										type="date"
										id="txtFfromDate"
										size="lg"
										label={_.GetLabel('From')}
										autocomplete="off"
										placeholder={_.GetLabel('pFromDate')}
										bind:value={$TransactionsInterface.ui.txtFfromDate} />
								</div>
								<div class="col col-12 col-md-3 mb-3 dmb0">
									<Input
										type="date"
										id="txtFtoDate"
										size="lg"
										label={_.GetLabel('To')}
										autocomplete="off"
										placeholder={_.GetLabel('pToDate')}
										bind:value={$TransactionsInterface.ui.txtFtoDate} />
								</div>
								<div class="col col-12 col-md-4 mb-3 dmb0">
									<label for="" class="muted t-6 db form-label">{_.GetLabel('Monthly')}:</label>
									<div class="modCheckBox mt-1_5">
										<ToggleSwitch bind:checked={$TransactionsInterface.ui.chkMonthly} />
									</div>
								</div>
								<div class="col col-12 col-md-12 col-lg-2">
									<div class="w100">
										<label for="" class="dn ddb form-label">&nbsp;</label>
										<span class="df flex-vm mdt tdt w100 d-grid gap-2">
											<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(4)} />
										</span>
									</div>
								</div>
							</div>
						</div>
						<div id="divResultFinancial" class="trans_results">
							{@html $TransactionsInterface.response.divResultFinancial}
						</div>
					</div>
					<div id="sw_debit" class="switch_tab_box {$TransactionsInterface.data.activeComponent === 'Debit' ? 'active' : ''}">
						<div class="row tight scheduleBoxWrp">
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Type')}
										id="cboType"
										items={[
											{ text: '< any >', value: '' },
											{ text: 'Unknown', value: '0' },
											{ text: 'Incoming', value: '1' },
											{ text: 'Service Fee', value: '2' },
											{ text: 'Service Tax', value: '3' },
											{ text: 'System Fee', value: '4' },
											{ text: 'Vendor', value: '5' },
											{ text: 'Taxable', value: '6' },
											{ text: 'Non Taxable', value: '7' },
											{ text: 'Refund', value: '8' },
											{ text: 'Transfer', value: '9' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboType} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Input
										type="date"
										id="txtFromDate"
										size="lg"
										label={_.GetLabel('From')}
										autocomplete="off"
										placeholder={_.GetLabel('pFromDate')}
										bind:value={$TransactionsInterface.ui.txtFromDate} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Input
										type="date"
										id="txtToDate"
										size="lg"
										label={_.GetLabel('To')}
										autocomplete="off"
										placeholder={_.GetLabel('pToDate')}
										bind:value={$TransactionsInterface.ui.txtToDate} />
								</div>
							</div>
							<Device type="desktop,tablet">
								<div class="col col-sm-3">
									<div class="fg mb-3">
										<Input
											type="text"
											id="txtID"
											size="lg"
											label={_.GetLabel('ID')}
											autocomplete="off"
											placeholder={_.GetLabel('pTranID')}
											bind:value={$TransactionsInterface.ui.txtID} />
									</div>
								</div>
							</Device>
						</div>
						<div class="row tight scheduleBoxWrp" id="trans_advtfilters1">
							<Device type="mobile">
								<div class="col col-sm-3">
									<div class="fg mb-3">
										<Input
											type="text"
											id="txtIDMobile"
											size="lg"
											label={_.GetLabel('ID')}
											autocomplete="off"
											placeholder={_.GetLabel('pTranID')}
											bind:value={$TransactionsInterface.ui.txtIDMobile} />
									</div>
								</div>
							</Device>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Vendor')}
										id="cboProfile"
										itemsConstructor="text:name,value:id"
										items={$TransactionsInterface.data.profiles}
										bind:selectedValue={$TransactionsInterface.ui.cboProfile} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Status')}
										id="cboStatus"
										items={[
											{ text: '< any >', value: '' },
											{ text: 'waiting admin confirmation', value: '-1' },
											{ text: 'unknown', value: '0' },
											{ text: 'Pending', value: '1' },
											{ text: 'Complete', value: '2' },
											{ text: 'Cancelled', value: '3' },
											{ text: 'Processing', value: '4' },
											{ text: 'Processing Int', value: '5' },
											{ text: 'Preparing Reserve', value: '6' },
											{ text: 'Processing', value: '7' },
											{ text: 'Almost Complete', value: '8' },
											{ text: 'Cleanup', value: '9' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboStatus} />
								</div>
							</div>
							<div class="col col-sm-3">
								<div class="fg mb-3">
									<Dropdown
										label={_.GetLabel('Invoice')}
										id="cboInvoice"
										items={[
											{ text: '< any >', value: '' },
											{ text: 'Attached All', value: '1' },
											{ text: 'Attached Internal', value: '2' },
											{ text: 'Attached Public', value: '3' },
											{ text: 'Attached Private', value: '4' },
											{ text: 'Pending Internal', value: '5' },
											{ text: 'Pending Public', value: '6' },
											{ text: 'Pending Private', value: '7' },
										]}
										bind:selectedValue={$TransactionsInterface.ui.cboInvoice} />
								</div>
							</div>
						</div>
						<Device type="mobile">
							<!-- toggleActive(this, 'trans_advtfilters1') -->
							<Button size="sm" className="round AlignCenter s__2 trans_toggleAdvFilters mb-3 mt-1" icon="icons" onClick={() => {}}>Advanced Filters</Button>
						</Device>
						<Button text={_.GetLabel('Search')} kind="primary" size="lg" className="btn-w2 btn-glow trans_acBtn mw100" onClick={() => core.search(2)} />
						<div id="divResultDebit" class="trans_results">
							{@html $TransactionsInterface.response.divResultDebit}
						</div>
					</div>
				</div>
			</div>
		</div>
		<div id="divResult" />
	</div>
{/if}
