<script lang="ts">
  import { Dropdown } from "../../../services/elements";
  import _ from "../../../services/utilities/languages";
  import { SettingsInterface, Settings } from "../services";

  const coreSettings = new Settings();
</script>

<div class="bg-white">
    <h5 class="my-4">{_.GetLabel("Self-Destructing History")}</h5>
    <p>
        Specify how long you would like to keep history of your payment transactions
    </p>

    {#if $SettingsInterface.data.customer && ($SettingsInterface.data.customer["historyDays"] ||$SettingsInterface.data.customer["historyDays"] == 0)}
        <div class="col-6">
            <Dropdown
                bind:selectedValue={$SettingsInterface.data.customer["historyDays"]}
                size="lg"
                on:select={() => coreSettings.saveCustomer(true, null, true)}
                items={[
                { text: "Keep All History", value: 0 },
                { text: "1 Week", value: 7 },
                { text: "1 Month", value: 30 },
                { text: "3 Months", value: 90 },
                { text: "6 Months", value: 180 },
                { text: "1 Year", value: 365 },
                ]}
                itemsConstructor="text:Value,value:value"
            />
        </div>
    {/if}
</div>
