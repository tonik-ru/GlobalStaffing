export class Regex {
	static Email(message = false) {
		let r;
		// r = /^(([^<>()[\]\\.,;:\s@"]+(\.[^<>()[\]\\.,;:\s@"]+)*)|(".+"))@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\])|(([a-zA-Z\-0-9]+\.)+[a-zA-Z]{2,}))$/g;
		r = /^(([^<>()\[\]\\.,;:\s@"]+(\.[^<>()\[\]\\.,;:\s@"]+)*)|(".+"))@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}])|(([a-zA-Z\-0-9]+\.)+[a-zA-Z]{2,}))$/g;
		if (message) {
			r = 'Entered text is not an email.';
		}
		return r;
	}
	static Password(message = false) {
		let r;
		r = /^(?=.*\d)(?=.*[a-z])(?=.*[A-Z])(?=.*[a-zA-Z]).{8,}$/g;
		//must contain at least eight characters, at least one number and both lower and uppercase letters and special characters
		if (message) {
			r = 'Must contain at least eight characters, at least one number, both lower and uppercase letters and special character.';
		}
		return r;
	}
	static Pin(message = false) {
		let r;
		r = /[0-9]{4,6}/g;
		//must contain at least 4 characters and only numbers
		if (message) {
			r = 'Must contain 4 or 6 numbers.';
		}
		return r;
	}
	static Space() {
		return /\s/g;
	}
	static Zip() {
		//can contains Letters, numbers
		return /^[/a-zA-Z0-9 -]+$/g;
	}
	static Phone() {
		return /^\+?[0-9-()+ ]+$/g;
	}
	static LettersNumbers() {
		return /^[a-zA-Z0-9 ]+$/g;
	}
	static phoneFullSplit() {
		return /(9[976]\d|8[987530]\d|6[987]\d|5[90]\d|42\d|3[875]\d|2[98654321]\d|9[8543210]|8[6421]|6[6543210]|5[87654321]|4[987654310]|3[9643210]|2[70]|7|1)\d{1,14}$/g;
	}
	static twoFa() {
		return /[^0-9]{1,6}$/;
	}
	static firstLastName() {
		return /[^a-zA-Z '.-]/g;
	}
	static digitsOnly() {
		return /\D/g;
	}
}
