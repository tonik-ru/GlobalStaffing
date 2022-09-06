import { src } from './general'

export class sortTable {
	ref;

	constructor(ref, sortableColumnsIndex) {
		this.ref = ref;
		let THs = ref.querySelectorAll('thead > tr> th');

		document.addEventListener('click', this.sort);
		this.addSortIcons(THs, sortableColumnsIndex);
	}

	sort = (event) => {
		if (this.ref && event.target && (event.target.classList.contains('sort-asc') || event.target.classList.contains('sort-desc'))) {
			this.changeSort(event);
		}
	};

	addSortIcons = (THs, sortableColumnsIndex) => {
		if (THs.length) {
			for (let i = 0; i < THs.length; i++) {
				if (sortableColumnsIndex.includes(i.toString())) {
					THs[i].insertAdjacentHTML('beforeend', `<span class='sort-icon'><img class='sort-asc' src='${src}/assets/content/icons/sort-amount-asc.svg' alt='sort' /></span>`);
				}
			}
		}
	};

	changeSort = (event) => {
		if (event && event.target) {
			let th = event.target.closest('th');
			if (!th) return;
			let thImg = th.querySelector('img');
			if (!thImg) return;

			if (thImg.classList.contains('sort-asc')) {
				thImg.setAttribute('src', `${src}/assets/content/icons/sort-amount-desc.svg`);
				thImg.classList.remove('sort-asc');
				thImg.classList.add('sort-desc');
				// sort that column ascending
				this.sortRows(th.cellIndex + 1, true);
			} else {
				thImg.setAttribute('src', `${src}/assets/content/icons/sort-amount-asc.svg`);
				thImg.classList.add('sort-asc');
				thImg.classList.remove('sort-desc');
				// sort that column descending
				this.sortRows(th.cellIndex + 1);
			}
			return;
		}
	};

	compareValues(a, b) {
		return a < b ? -1 : a > b ? 1 : 0;
	}

	compareValuesDesc(a, b) {
		return a > b ? -1 : a < b ? 1 : 0;
	}

	sortRows(column, desc = false) {
		// get all the rows in this table:
		let rows = Array.from(this.ref.querySelectorAll(`tr.gridRow`));
		// but ignore the heading row:
		// rows = rows.slice(1);

		let qs = `td:nth-child(${column})`;
		rows.sort((r1: any, r2: any) => {
			let t1 = r1.querySelector(qs);
			let t2 = r2.querySelector(qs);
			if (desc) {
				return this.compareValuesDesc(t1.textContent, t2.textContent);
			}
			return this.compareValues(t1.textContent, t2.textContent);
		});

		rows.forEach((row) => this.ref.appendChild(row));
	}
}

export class filterTable {
	ref;

	constructor(ref, filterColumns) {
		this.ref = ref;
		let THs = ref.querySelectorAll('thead > tr> th');

		document.addEventListener('click', this.filter);
		this.addFilterIcons(THs, filterColumns);
	}

	removePopup = () => {
		let filter_popup = document.getElementById('filter_popup');
		if (filter_popup) {
			filter_popup.remove();
		}
	};
	filter = (event) => {
		if (this.ref && event.target && event.target.classList.contains('dots')) {
			// this.changeSort(event);
			this.removePopup();

			let th = event.target.closest('th');
			th.insertAdjacentHTML(
				'beforeend',
				`
            <div id="filter_popup" class="bg-white shadow-ticket gap-3 flex-column p-3" style="width: 310px; position: absolute; display: block;">
                <span class="close" onclick="document.getElementById('filter_popup').style.display = 'none';"> <img class="p-a c-p" src='${src}/assets/content/icons/close.svg' alt='close' /></span>
                <div class="d-flex flex-row gap-2">
			        <div class="flex-1">
			            <select class="form-control">
			                <option value="contains">Contains</option>
			                <option value="Equal">Equal</option>
			                <option value="Greater">Greater</option>
			                <option value="Less">Less</option>
			            </select>
			        </div>
			        <div class="flex-1">
			            <input class="form-control md" placeholder="Fiter value" />
			        </div>
			    </div>
			</div>
            `
			);
		}
	};

	addFilterIcons = (THs, filterColumns) => {
		if (THs.length) {
			for (let i = 0; i < THs.length; i++) {
				if (filterColumns.includes(i.toString())) {
					THs[i].insertAdjacentHTML('beforeend', `<span class='dots'><img class='c-p dots' src='${src}/assets/content/icons/menu-dots-straight.svg' alt='filter' /></span>`);
				}
			}
		}
	};
}
