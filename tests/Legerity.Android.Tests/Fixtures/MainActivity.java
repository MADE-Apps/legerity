package com.legerity.testfixture;

import android.app.Activity;
import android.os.Bundle;
import android.widget.ArrayAdapter;
import android.widget.CheckBox;
import android.widget.DatePicker;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.RadioButton;
import android.widget.ScrollView;
import android.widget.Spinner;
import android.widget.Switch;
import android.widget.TextView;
import android.widget.ToggleButton;

public class MainActivity extends Activity {
    @Override
    public void onCreate(Bundle state) {
        super.onCreate(state);

        LinearLayout controls = new LinearLayout(this);
        controls.setOrientation(LinearLayout.VERTICAL);
        controls.setFocusableInTouchMode(true);
        ScrollView scroll = new ScrollView(this);
        scroll.addView(controls);
        setContentView(scroll);
        controls.requestFocus();

        EditText edit = new EditText(this);
        edit.setId(R.id.editText1);
        controls.addView(edit);

        ToggleButton toggle = new ToggleButton(this);
        toggle.setId(R.id.toggleButton1);
        controls.addView(toggle);

        CheckBox check = new CheckBox(this);
        check.setId(R.id.checkBox1);
        check.setText("Checkbox");
        controls.addView(check);

        RadioButton radio = new RadioButton(this);
        radio.setId(R.id.radioButton1);
        radio.setText("Radio");
        controls.addView(radio);

        Switch switchControl = new Switch(this);
        switchControl.setId(R.id.switch1);
        switchControl.setText("Switch");
        controls.addView(switchControl);

        Spinner spinner = new Spinner(this);
        spinner.setId(R.id.spinner1);
        ArrayAdapter<String> countries = new ArrayAdapter<>(this,
                android.R.layout.simple_spinner_item, new String[] { "Canada", "Austria" });
        countries.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
        spinner.setAdapter(countries);
        controls.addView(spinner);

        TextView label = new TextView(this);
        label.setId(R.id.textView1);
        label.setText("Hello World!");
        controls.addView(label);

        DatePicker date = new DatePicker(this);
        date.setId(R.id.datePicker1);
        controls.addView(date);
    }
}
