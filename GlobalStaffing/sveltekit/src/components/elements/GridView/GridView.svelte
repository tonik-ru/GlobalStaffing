<script lang="ts">
	import GridRow from './GridRow.svelte';
	import { CheckboxBasic } from '../../../services/elements';
	import { sortTable } from '../../../services/utilities/tablehandler';

	import { createEventDispatcher, onMount } from 'svelte';

	const fire = createEventDispatcher();

	/**
	 * Iteration key
	 */
	export let iteration_key = 'id',
		/**
		 * Contains all the results that needs to be displayed
		 */
		data: any = [],
		/**
		 * Table column names. {db_field_name: column_name}
		 */
		columns: any = {},
		/**
		 * Determines if a transision effect is used
		 */
		transition = false,
		/**
		 * Determines whether rows are clickable or not
		 */
		clickableRows = false,
		/**
		 * Determines if selecting multiple rows and doing multiple actions is allowed
		 */
		bulk_actions = false,
		/**
		 *Determines if all rows are selected
		 */
		selectAll = false,
		/**
		 * List of unique IDs of all the selected rows
		 */
		selectedIds: any = [],
		/**
		 * Colour of the `select all` checkbox
		 */
		selectAllCheckboxColor = 'primary',
		/**
		 * Color of the checkbox on each row
		 */
		selectCheckboxColor = 'info',
		/**
		 * Size of the checkbox
		 */
		selectCheckboxSize = 'medium',
		/**
		 * Contains all custom values for each column
		 */
		valueTransformers: any = {},
		/**
		 * CSS classes for each column
		 */
		classTransformers: any = {},
		/**
		 * CSS styles for each column
		 */
		styleTransformers: any = {},
		/**
		 * Contains list of columns which can be visible or not
		 */
		visibilityMap: any = {},
		/**
		 * Contains list of columns with its custom cell component
		 */
		cellComponentMap: any = {},
		/**
		 * Contains a custom row component
		 * @default "GridRow"
		 */
		rowComponent = GridRow,
		tiny = false,
		headerClass: any = {},
		sortableColumnsIndex: any = undefined;

	$: mainRowComponent = rowComponent ? rowComponent : GridRow;
	$: column_keys = columns ? Object.keys(columns) : [];

	$: transforms = (column: any, row: any) => {
		if (valueTransformers && valueTransformers[column] && row) {
			return valueTransformers[column](row[column], row);
		}

		return row[column];
	};

	$: isVisible = (column: any) => {
		if (visibilityMap && typeof visibilityMap[column] != 'undefined' && visibilityMap[column] === false) {
			return false;
		}
		return true;
	};

	$: classNames = (column: any, row: any) => {
		if (classTransformers && classTransformers[column] && row) {
			return classTransformers[column](row[column], row);
		}

		return '';
	};

	$: styles = (column: any, row: any) => {
		if (styleTransformers && styleTransformers[column] && row) {
			return styleTransformers[column](row[column], row);
		}

		return '';
	};

	$: cellComponent = (column: any, row: any) => {
		if (cellComponentMap && cellComponentMap[column] && row) {
			return cellComponentMap[column](row[column], row);
		}

		return null;
	};

	if (sortableColumnsIndex && sortableColumnsIndex.indexOf(',') > -1) {
		sortableColumnsIndex = sortableColumnsIndex.split(',');
	}
	let ref: any;

	onMount(() => {
		if (ref && sortableColumnsIndex && sortableColumnsIndex.length) {
			new sortTable(ref, sortableColumnsIndex);
		}
	});
	function changed() {
		/**
		 * Fires an event every time the `select all` checkbox is toggled
		 */
		fire('toggleSelectAll', selectAll);
	}
</script>

<!--
  @component


  @param {string} [iteration_key="id"] - Iteration key, Default: `"id"`
  @param {array} [data=[]] - Contains all the results that needs to be displayed, Default: `[]`
  @param {object} [columns={}] - Table column names. {db_field_name: column_name}, Default: `{}`
  @param {boolean} [transition=false] - Determines if a transision effect is used, Default: `false`
  @param {boolean} [is_striped=true] - Determines whether to use alternating row shading in the table view, Default: `true`
  @param {boolean} [clickableRows=false] - Determines whether rows are clickable or not, Default: `false`
  @param {boolean} [bulk_actions=false] - Determines if selecting multiple rows and doing multiple actions is allowed, Default: `false`
  @param {boolean} [selectAll=false] - Determines if all rows are selected, Default: `false`
  @param {array} [selectedIds=[]] - List of unique IDs of all the selected rows, Default: `[]`
  @param {string} [selectAllCheckboxColor="primary"] - Colour of the `select all` checkbox, Default: `"primary"`
  @param {string} [selectCheckboxColor="info"] - Color of the checkbox on each row, Default: `"info"`
  @param {string} [selectCheckboxSize="medium"] - Size of the checkbox, Default: `"medium"`
  @param {object} [valueTransformers={}] - Contains all custom values for each column, Default: `{}`
  @param {object} [classTransformers={}] - CSS classes for each column, Default: `{}`
  @param {object} [styleTransformers={}] - CSS styles for each column, Default: `{}`
  @param {object} [visibilityMap={}] - Contains list of columns which can be visible or not, Default: `{}`
  @param {object} [cellComponentMap={}] - Contains list of columns with its custom cell component, Default: `{}`
  @param {any} [rowComponent="GridRow"] - Contains a custom row component, Default: `"GridRow"`

  ### Events
  - `toggleSelectAll` - Fires an event every time the `select all` checkbox is toggled
  - `rowClick`
  - `rowSelectChecked`
  - `_forwardEvent`

-->
<div class="grid_regular borderRadius shadow-normal" data-cy="data-table">
	<table bind:this={ref} class="cell-valignMiddle {tiny ? 'noAction tiny' : ''} {clickableRows ? 'is-hoverable' : ''} is-bordered">
		<thead>
			<tr>
				{#if bulk_actions}
					<th style="width: 30px">
						<CheckboxBasic bind:checked={selectAll} />
					</th>
				{/if}
				{#each column_keys as column}
					{#if isVisible(column)}
						<th class={headerClass[column]}>{columns[column]}</th>
					{/if}
				{/each}
			</tr>
		</thead>
		<tbody data-cy="grid-view-tbody">
			{#each data as row, row_index (row[iteration_key])}
				<svelte:component
					this={mainRowComponent}
					on:rowClick
					on:rowSelectChecked
					on:_forwardEvent
					{row_index}
					{transition}
					{column_keys}
					{clickableRows}
					{isVisible}
					{transforms}
					{classNames}
					{styles}
					{cellComponent}
					{row}
					{bulk_actions}
					{selectedIds}
					{selectCheckboxColor}
					{selectCheckboxSize}
					checked={selectAll}
				/>
			{/each}
		</tbody>
	</table>
</div>
