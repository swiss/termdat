import {DatePipe} from '@angular/common';
import {ChangeDetectionStrategy, Component, DestroyRef, inject, OnInit, signal} from '@angular/core';
import {takeUntilDestroyed} from '@angular/core/rxjs-interop';
import {AbstractControl, FormBuilder, FormGroup, ReactiveFormsModule} from '@angular/forms';
import {MatButton, MatIconButton} from '@angular/material/button';
import {MatDatepicker, MatDatepickerInput, MatDatepickerToggle} from '@angular/material/datepicker';
import {MatDialog} from '@angular/material/dialog';
import {MatFormField, MatLabel, MatSuffix} from '@angular/material/form-field';
import {MatIcon} from '@angular/material/icon';
import {MatInput} from '@angular/material/input';
import {MatPaginator, PageEvent} from '@angular/material/paginator';
import {MatSort, MatSortHeader, Sort} from '@angular/material/sort';
import {
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatNoDataRow,
    MatRow,
    MatRowDef,
    MatTable,
} from '@angular/material/table';
import {MatTooltip} from '@angular/material/tooltip';
import {TranslatePipe, TranslateService} from '@ngx-translate/core';
import {ObButtonDirective, ObInputClearDirective, ObNotificationService, ObUnsavedChangesDirective} from '@oblique/oblique';
import {StatisticSearchResult} from 'api/StatisticSearchResult';
import {StatisticSummary} from 'api/StatisticSummary';
import {merge, Observable, Subject} from 'rxjs';
import {catchError, distinctUntilChanged, filter, finalize, skip, startWith, switchMap} from 'rxjs/operators';
import {ConfirmData} from '../../shared/confirm-delete-dialog/confirm-data';
import {ConfirmDeleteDialogComponent} from '../../shared/confirm-delete-dialog/confirm-delete-dialog.component';
import {currentLang} from '../../shared/current-lang';
import {ErrorService} from '../../shared/error.service';
import {Pagination} from '../../shared/Pagination';
import {mapToPagination} from '../../shared/PaginationMapper';
import {mapToSortString} from '../../shared/SortMapper';
import {TdMatTableDataSource} from '../../shared/td-mat-table-data-source';
import {StatisticService} from './statistic.service';

@Component({
    selector: 'td-statistic',
    templateUrl: './statistic.component.html',
    styleUrls: ['./statistic.component.scss'],
    changeDetection: ChangeDetectionStrategy.OnPush,
    imports: [
        MatButton,
        ObButtonDirective,
        ReactiveFormsModule,
        MatFormField,
        MatLabel,
        MatInput,
        ObInputClearDirective,
        MatIcon,
        MatDatepickerInput,
        MatDatepickerToggle,
        MatSuffix,
        MatDatepicker,
        MatPaginator,
        MatTable,
        MatSort,
        MatColumnDef,
        MatHeaderCellDef,
        MatHeaderCell,
        MatSortHeader,
        MatTooltip,
        MatCellDef,
        MatCell,
        MatIconButton,
        MatHeaderRowDef,
        MatHeaderRow,
        MatRowDef,
        MatRow,
        MatNoDataRow,
        DatePipe,
        TranslatePipe,
        ObUnsavedChangesDirective,
    ],
})
export class StatisticComponent implements OnInit {
    private readonly formBuilder = inject(FormBuilder);
    private readonly statisticService = inject(StatisticService);
    private readonly translateService = inject(TranslateService);
    private readonly errorService = inject(ErrorService);
    private readonly dialog = inject(MatDialog);
    private readonly notificationService = inject(ObNotificationService);
    private readonly destroyRef = inject(DestroyRef);

    pageSizeOptions: number[] = [10, 20, 30, 40, 50, 100];
    defaultPageSize = 20;

    fromDateMin = new Date(new Date().setFullYear(new Date().getFullYear() - 1));
    toDateMax = new Date(new Date().setDate(new Date().getDate() + 1));

    readonly fromDateMax = signal<Date | undefined>(undefined);
    readonly toDateMin = signal<Date | undefined>(undefined);

    fromDate?: Date;
    toDate?: Date;

    readonly dateFilterChanged = signal(false);

    events: string[] = [];

    statistics?: StatisticSummary[] | undefined;
    readonly searchResult = signal<StatisticSearchResult | undefined>(undefined);

    displayedColumns: string[] = ['id', 'searchText', 'languages', 'searchFields', 'numberOfSearches', 'dateLastSearch', 'action'];
    dataSource: TdMatTableDataSource<StatisticSummary> = new TdMatTableDataSource();

    readonly pagination = signal<Pagination | undefined>(undefined);
    sortState?: Sort;
    sortField = '-dateLastSearch';

    readonly formGroup: FormGroup = this.formBuilder.group({});

    private filterTextControl!: AbstractControl;
    private fromDateControl!: AbstractControl;
    private toDateControl!: AbstractControl;

    private readonly reload = new Subject<void>();

    ngOnInit(): void {
        this.setupForm();
        this.loadPagination();

        merge(
            this.reload,
            this.translateService.onLangChange,
            this.changedValues(this.fromDateControl),
            this.changedValues(this.toDateControl),
            this.changedValues(this.filterTextControl)
        )
            .pipe(
                switchMap(() => this.search()),
                takeUntilDestroyed(this.destroyRef)
            )
            .subscribe(result => {
                this.updateDatePickerMinMaxValues();
                this.showResult(result);
            });

        this.reload.next();
    }

    loadPagination() {
        this.pagination.set(this.defaultPagination());
    }

    sort(sort: Sort): void {
        this.sortState = sort;

        this.search()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe(result => this.showResult(result));
    }

    page(pageEvent: PageEvent) {
        this.pagination.set(mapToPagination(pageEvent));

        this.search()
            .pipe(takeUntilDestroyed(this.destroyRef))
            .subscribe(result => this.showResult(result));
    }

    search(): Observable<StatisticSearchResult> {
        this.sortField = mapToSortString(this.sortState!);

        return this.statisticService.getStatisticsBySearchQuery(
            this.pagination()!,
            this.sortField,
            this.filterTextControl.value,
            this.fromDateControl.value,
            this.toDateControl.value
        );
    }

    clearFilter(): void {
        this.dataSource.filter = '';
        this.filterTextControl.setValue('');

        this.dataSource.paginator?.firstPage();
    }

    delete(statistic: StatisticSummary): void {
        this.dialog
            .open<ConfirmDeleteDialogComponent, ConfirmData>(ConfirmDeleteDialogComponent, {
                data: {
                    title: 'statistic.delete.title',
                    text: 'statistic.delete.text',
                    textValue: statistic,
                    confirm: 'statistic.delete.confirm',
                },
            })
            .afterClosed()
            .pipe(
                filter(confirmed => !!confirmed),
                switchMap(() => this.statisticService.delete(statistic.id)),
                catchError(error => this.errorService.handleHttpError(error, 'statistic.notification.deleteError')),
                finalize(() => {
                    this.reload.next();
                })
            )
            .subscribe(() =>
                this.notificationService.success({
                    title: 'statistic.delete.successTitle',
                    message: 'statistic.delete.successMessage',
                })
            );
    }

    bulkDelete(): void {
        const phrase = this.filterTextControl.value;
        const fromDate = this.fromDateControl.value;
        const toDate = this.toDateControl.value;

        this.deleteSelection(phrase, fromDate, toDate);
    }

    private readonly defaultPagination = (): Pagination => {
        return {
            pageSize: 20,
            pageIndex: 0,
        };
    };

    private deleteSelection(phrase: string, fromDate: Date, toDate: Date): void {
        const deleteRecords = this.dataSource.data.length;

        this.dialog
            .open<ConfirmDeleteDialogComponent, ConfirmData>(ConfirmDeleteDialogComponent, {
                data: {
                    title: 'statistic.bulkDelete.title',
                    text: 'statistic.bulkDelete.text',
                    textValue: {deleteRecords},
                    confirm: 'statistic.bulkDelete.confirm',
                },
            })
            .afterClosed()
            .pipe(
                filter(confirmed => !!confirmed),
                switchMap(() => this.statisticService.deleteSelection(this.pagination()!, this.sortField, phrase, fromDate, toDate)),
                catchError(error => this.errorService.handleHttpError(error, 'statistic.notification.deleteError')),
                finalize(() => {
                    this.reload.next();
                })
            )
            .subscribe(() =>
                this.notificationService.success({
                    title: 'statistic.bulkDelete.successTitle',
                    message: 'statistic.bulkDelete.successMessage',
                })
            );
    }

    // A changed date range re-validates both date controls, which emit their unchanged values again; only a changed value starts a new search.
    private changedValues(control: AbstractControl): Observable<unknown> {
        return control.valueChanges.pipe(startWith(control.value), distinctUntilChanged(), skip(1));
    }

    private showResult(result: StatisticSearchResult): void {
        this.searchResult.set(result);
        this.dataSource.data = result.statistics;
        this.statistics = result.statistics;
        this.dataSource.language = currentLang(this.translateService);
    }

    private updateDatePickerMinMaxValues() {
        this.dateFilterChanged.set(true);

        const dateFrom = this.fromDateControl.valid ? this.fromDateControl.value : undefined;
        const dateTo = this.toDateControl.valid ? this.toDateControl.value : undefined;

        this.fromDate = dateFrom;
        this.toDate = dateTo;

        this.fromDateMax.set(dateTo);
        this.toDateMin.set(dateFrom);
    }

    private setupForm(): void {
        this.formGroup.reset();

        this.formGroup.setControl('filterText', this.formBuilder.control(null));
        this.formGroup.setControl('fromDate', this.formBuilder.control(this.fromDateMin ?? null));
        this.formGroup.setControl('toDate', this.formBuilder.control(this.toDateMax ?? null));

        this.filterTextControl = this.formGroup.get('filterText') as AbstractControl;
        this.fromDateControl = this.formGroup.get('fromDate') as AbstractControl;
        this.toDateControl = this.formGroup.get('toDate') as AbstractControl;
    }
}
