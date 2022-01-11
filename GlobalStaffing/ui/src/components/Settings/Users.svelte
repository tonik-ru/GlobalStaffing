<script lang="ts">
  import {Button, Table, Context} from '../../services/elements';

  let sample_data = [
    {name: 'A', address: 'address', phone: '121212'},
    {name: 'B', address: 'address', phone: '121212'},
    {name: 'C', address: 'address', phone: '121212'},
    {name: 'D', address: 'address', phone: '121212'},
    {name: 'E', address: 'address', phone: '121212'},
  ]

</script>

<div class="bg-white p30 shadow-ticket">
  <div class="row py-4">
    <div class="d-flex justify-content-between">
      <div>
        <h4>Users</h4>
      </div>
      <div>
        <Button size="lg" text="Invite User" icon="add-plus" iconSize="xxxxs" />
      </div>
    </div>
  </div>
  <!-- <div class="row"> -->
    <Table tiny id="usersTable" mobileColumnsIndex="0,1">
      <thead>
        <tr>
          <th>Username</th>          
          <th>First Name</th>
          <th>Last Name</th>
          <th class="fs80">Transfer</th>          
          <th class="fs80">Profiles</th>
          <th class="fs80">Recipients</th>
          <th class="action"></th>
        </tr>
      </thead>
  
      <tbody>
        {#each sample_data as item}
          <tr class="gridRow">
            <td>{item.name}</td>
            <td>{item.address}</td>
            <td>{item.phone}</td>
            <td></td>
            <td></td>
            <td></td>
            <td class="action">
              <Context items={[
                {text: "Rename", value: 1,  },
                {text: "Invalidate", value: 2, }
              ]} />
            </td>
  
          </tr>
        {/each}
      </tbody>
    </Table>
  <!-- </div> -->

</div>