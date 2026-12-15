import { Component } from '@angular/core';
import { MatTabsModule } from '@angular/material/tabs';
import { CasesTab } from '../../components/cases-tab/cases-tab';
import { DisputesTab } from '../../components/disputes-tab/disputes-tab';

@Component({
  selector: 'app-moderation',
  imports: [MatTabsModule, DisputesTab, CasesTab],
  templateUrl: './moderation.html',
  styleUrl: './moderation.scss',
})
export class Moderation {}