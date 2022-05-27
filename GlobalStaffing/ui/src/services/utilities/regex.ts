export class Regex {
	static Email() {
		return /^(([^<>()[\]\\.,;:\s@\"]+(\.[^<>()[\]\\.,;:\s@\"]+)*)|(\".+\"))@((\[[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\.[0-9]{1,3}\])|(([a-zA-Z\-0-9]+\.)+[a-zA-Z]{2,}))$/g;
	}
	static Password() {
		//must contain at least eight characters, at least one number and both lower and uppercase letters and special characters
		return /^(?=.*\d)(?=.*[a-z])(?=.*[A-Z])(?=.*[a-zA-Z]).{8,}$/g;
	}
	static Pin() {
		//must contain at least 4 characters and only numbers
		return /^[0-9]{4,6}$/;
	}
	static Space() {
		return /\s/g;
	}
	static Zip() {
		//can contains Letters, numbers
		return /^[/a-zA-Z0-9 -]+$/g;
	}
	static Phone() {
		return /^\+?[0-9-()+]+$/g;
	}
	static LettersNumbers() {
		return /^[a-zA-Z0-9 ]+$/g;
	}
}
