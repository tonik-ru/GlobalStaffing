<script lang="ts">
  import {Button, Dropdown, Table, Tabs} from '../../services/elements';
  let activeComponent = 'History';

  let sample_data = [
    {type: 'A', address: 'address', fee: '121212'},
    {type: 'B', address: 'address', fee: '121212'},
    {type: 'C', address: 'address', fee: '121212'},
    {type: 'D', address: 'address', fee: '121212'},
  ];
  let items = [
    {text: 'Off', value: '0'},
    {text: '$20.00', value: '20'},
    {text: '$30.00', value: '30'},
    {text: '$40.00', value: '40'},
    {text: '$50.00', value: '50'},
    {text: '$100.00', value: '100'},
  ];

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
          <span>$0.00</span>
        </span>
        <span class="db text-center">Gas Account Balance</span>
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
          <a href="javascript:void(0)" class="btn btn-primary btn-sm round">Fund Manually</a>
      </div>

    </div>
    <div class="form_regular w100 maxw100 borderRadius shadow-normal mb-0 mp0 mshadow_n mmb-2">
        <div class="float-end">
            <button type="button" value="Download" class="btn btn-default btn-xxs round mt-2 mmt-0">Download</button>
        </div>
        <h3 class="mb-0 mh5 mfl mmt-1 mh5">Transaction History</h3>
    </div>

    <Table id='detailsTable'>
      <thead>
        <tr>
          <th>Type</th>          
          <th>Fee</th>
        </tr>
      </thead>
  
      <tbody>
        {#each sample_data as item}
          <tr class="gridRow">
            <td>{item.type}</td>
            <td>{item.fee}</td>
  
          </tr>
        {/each}
      </tbody>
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
    
        <tbody>
          {#each sample_data as item}
            <tr class="gridRow">
              <td>{item.type}</td>
              <td>{item.fee}</td>
    
            </tr>
          {/each}
        </tbody>
      </Table>
    </div>
  </div>


</div>