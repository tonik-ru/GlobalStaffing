<script lang="ts">
  import { onMount } from 'svelte';
  import {ModalHandler, Dropdown, Table, Tabs, Label, Input} from '../../services/elements';
  import _ from '../../services/utilities/languages';
  import { Billing, SettingsInterface } from './services';
  import { FormatString } from '../../services/utilities/format';
  import { accountInformation } from '../../services/utilities/stores'

  const coreSettings = new Billing;

  let activeComponent = 'History';

  let items = [
    {text: 'Off', value: '0'},
    {text: '$20.00', value: '20'},
    {text: '$30.00', value: '30'},
    {text: '$40.00', value: '40'},
    {text: '$50.00', value: '50'},
    {text: '$100.00', value: '100'},
  ];

  let openModal = false;

  onMount(async() => {
    await coreSettings.getTransactionFees();
  });

  const saveReplenish = async () => {
    // will set amount from radio
    let amount = 100;
    await coreSettings.saveReplenishAmount(amount);

  }

  const saveManulReplenish = async () => {
    // will set amount from radio
    let amount = 100;
    await coreSettings.saveReplenishAmount(amount);

  }
  let modalValue;

</script>

<div class="bg-white py-2 shadow-ticket">
  
  <h4 class="p-4">Gas Account</h4>
  <Tabs 
    sub
    tabs={[
            {name: 'History', title: 'History'}, 
            {name: 'Details', title: 'Details'},
          ]} 
    bind:activeComponent
  />

  <div class="{activeComponent == 'History' ? '' : 'dn'}">
    <div class="billing_acc_info p30 mp0 mb-4">
      <div class="form_regular mb-0 borderRadius shadow-normal p-r pt-4 pb-4" style="max-width: 400px; z-index: 2;">
        <span class="h2 t-6 db mb-0 text-center">
          <span>{FormatString.Currency($accountInformation.escrow)}</span>
        </span>
        <span class="db text-center">{_.GetLabel('Gas Account Balance')}</span>
      </div>

      <div class="form_regular mt-0 borderRadius shadow-normal pt-3 pb-3 mb-4" style="max-width:400px; background:#F9FAFC;">
        <div class="form-row align-items-center justify-content-center">
            <div class="col-auto">
                <label class="form-check-label t-6" for="inlineFormInput">Auto Replenish</label>
            </div>
            <div class="col-auto">
              <Dropdown items={items}/>
            </div>
         </div>

      </div>

      <div class="w100 dt AlignCenter text-center" style="max-width:340px;">
          <p class="smaller">In order not to delay settlement of transactions, system needs to have available funds in Gas Account. Otherwise your transaction will take longer to complete.</p>
          <a href="javascript:void(0)" class="btn btn-primary btn-sm round" on:click={() => {openModal = true; modalValue = 'fundManual'}}>Fund Manually</a>
      </div>

    </div>
    <div class="form_regular w100 maxw100 borderRadius shadow-normal mb-0 mp0 mshadow_n mmb-2">
        <div class="float-end">
            <button type="button" value="Download" class="btn btn-default btn-xxs round mt-2 mmt-0" on:click={()=>{openModal=true; modalValue='download'}}>Download</button>
        </div>
        <h3 class="mb-0 mh5 mfl mmt-1 mh5">Transaction History</h3>
    </div>

    <Table id='detailsTable'>
      <thead>
        <tr>
          <th>Date</th>          
          <th>ID</th>
          <th>Type</th>          
          <th>Recipient</th>
          <th>Amount</th>
          <th>Fee</th>
        </tr>
      </thead>
      {#if $SettingsInterface.data.transactions}
      <tbody>
        {#each $SettingsInterface.data.transactions as item}
          <tr class="gridRow">
            <td>{(item)}</td>
            <td>Gas Prices</td>
            <td>Gas Prices</td>
            <td>Gas Prices</td>
            <td>Gas Prices</td>
            <td>Gas Prices</td>
          </tr>
        {/each}
      </tbody>
      {/if}
    </Table>

  </div>
  
  <div class="{activeComponent == 'Details' ? '' : 'dn'}">
    <div class="p-4">
      <Table id='detailsTable'>
        <thead>
          <tr>
            <th>Type</th>
            <th>Fee</th>
          </tr>
        </thead>
        {#if $SettingsInterface.data.transactionFees}
          <tbody>
            {#each $SettingsInterface.data.transactionFees as item}
              <tr class="gridRow">
                <td>{_.GetLabel(item.ID)}</td>
                <td>{item.Value}</td>
      
              </tr>
            {/each}
          </tbody>
        {/if}
      </Table>
    </div>
  </div>

  
  {#if openModal && modalValue == 'fundManual'}
    <ModalHandler title="Manual Fee Replenishment" type="Modal" on:submit={saveReplenish} bind:open={openModal} actionText="Replenish">

      <span class="db">Available Replenish Packages:</span>
      <div class="editModuleBody widget ns">
        <div class="manReplOptions modRadioCards">
            <input type="radio" id="chkFund1" name="chkFund" value="100"> <label class="form-label" for="chkFund1"><span class="db">$100</span><span class="db manReplDscnt">&nbsp;</span></label>
            <input type="radio" id="chkFund2" name="chkFund" value="500"> <label class="form-label" for="chkFund2"><span class="db">$500</span><span class="db manReplDscnt">+ $10 free</span></label>
            <input type="radio" id="chkFund3" name="chkFund" value="1000"> <label class="form-label" for="chkFund3"><span class="db">$1000</span><span class="db manReplDscnt"> + $30 free</span></label>
        </div>
        <br>
        <span class="db mb-3">Above amount will be deducted from your account right away.  It will appear in your Gas Account within few min</span> <span class="db mb-3">Gas Account is used to pay for future transactions and doesn't expire</span>
      </div>
    </ModalHandler>
  {/if}
  {#if openModal && modalValue == 'download'}
    <ModalHandler title="Download Your Transaction History" type="Modal" on:submit={saveReplenish} bind:open={openModal} actionText="Download">
        <Label text='From Date:' className='mx-auto w-50 fs-6'/>
        <Input type='date' className='mx-auto w-50 mb-4'></Input>
        <Label text='To Date:' className='mx-auto w-50 fs-6'/>
        <Input type='date' className='mx-auto w-50'></Input>
    </ModalHandler>
  {/if}

</div>